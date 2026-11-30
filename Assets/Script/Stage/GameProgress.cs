using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class GameProgress
{
    public static int Gold { get; private set; }
    public static string EquippedWeaponId { get; private set; } = string.Empty;
    public static event Action<int> GoldChanged;
    public static event Action SaveStarted;
    public static event Action<bool> SaveFinished;

    static Dictionary<string, int> upgradeLevels = new();
    static Dictionary<UpgradeType, float> statBonuses = new();
    static ProgressSaveFile saveFile;

    static ProgressSaveFile SaveFile => saveFile ??=
        new ProgressSaveFile(Path.Combine(Application.persistentDataPath, "progress.json"));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        Gold = 0;
        EquippedWeaponId = string.Empty;
        upgradeLevels.Clear();
        statBonuses.Clear();
        GoldChanged = null;
        SaveStarted = null;
        SaveFinished = null;
        saveFile = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadOnStartup() => Load();

    public static float GetStatBonus(UpgradeType type)
    {
        return statBonuses.TryGetValue(type, out float bonus) ? bonus : 0f;
    }

    public static void AddGold(int amount)
    {
        if (amount < 0)
            return;

        Gold = (int)Math.Min((long)Gold + amount, int.MaxValue);
        SaveAndNotify();
        Debug.Log($"추가 금액: {amount}G / 현재 잔액: {Gold}G");
    }

    public static int GetUpgradeLevel(string id)
    {
        return upgradeLevels.TryGetValue(id, out int level) ? level : 0;
    }

    public static bool BuyUpgrade(string id, int cost)
    {
        return TryBuyUpgrade(id, cost, null, 0f);
    }

    public static bool BuyUpgrade(StoreUpgradeData data)
    {
        if (data == null || !data.IsValid)
            return false;

        return data is WeaponUpgradeData weapon
            ? BuyOrEquipWeapon(weapon)
            : TryBuyUpgrade(data.Id, data.Cost, data.Type, data.IncreasePerLevel);
    }

    static bool BuyOrEquipWeapon(WeaponUpgradeData weapon)
    {
        if (EquippedWeaponId == weapon.Id)
            return false;

        if (GetUpgradeLevel(weapon.Id) == 0)
        {
            if (Gold < weapon.Cost)
                return false;

            Gold -= weapon.Cost;
            upgradeLevels[weapon.Id] = 1;
        }

        EquippedWeaponId = weapon.Id;
        SaveAndNotify();
        return true;
    }

    public static void EquipDefaultWeapon()
    {
        if (string.IsNullOrEmpty(EquippedWeaponId))
            return;

        EquippedWeaponId = string.Empty;
        SaveAndNotify();
    }

    static bool TryBuyUpgrade(string id, int cost, UpgradeType? type, float increase)
    {
        if (string.IsNullOrWhiteSpace(id) || cost < 0 || Gold < cost)
            return false;

        int level = GetUpgradeLevel(id);
        float bonus = type.HasValue ? GetStatBonus(type.Value) + increase : 0f;
        if (level == int.MaxValue || float.IsNaN(bonus) || float.IsInfinity(bonus))
            return false;

        Gold -= cost;
        upgradeLevels[id] = level + 1;
        if (type.HasValue)
            statBonuses[type.Value] = bonus;
        SaveAndNotify();

        return true;
    }

    static void SaveAndNotify()
    {
        Save();
        GoldChanged?.Invoke(Gold);
    }

    public static bool Save()
    {
        var snapshot = new ProgressSaveData
        {
            version = ProgressSaveData.CurrentVersion,
            gold = Gold,
            equippedWeaponId = EquippedWeaponId
        };
        foreach (var (id, level) in upgradeLevels)
            snapshot.upgrades.Add(new SavedUpgrade { id = id, level = level });
        foreach (var (type, amount) in statBonuses)
            snapshot.statBonuses.Add(new SavedStatBonus { type = type, amount = amount });
        return WriteSnapshot(snapshot);
    }

    static bool WriteSnapshot(ProgressSaveData snapshot)
    {
        SaveStarted?.Invoke();
        bool succeeded = SaveFile.TryWrite(snapshot);
        SaveFinished?.Invoke(succeeded);
        return succeeded;
    }

    public static bool Load()
    {
        if (!SaveFile.TryRead(out ProgressSaveData snapshot))
            return false;

        if (!TryApplySnapshot(snapshot))
        {
            Debug.LogWarning("저장 데이터 형식이 올바르지 않습니다.");
            return false;
        }

        GoldChanged?.Invoke(Gold);
        return true;
    }

    static bool TryApplySnapshot(ProgressSaveData snapshot)
    {
        if (snapshot == null || snapshot.version != ProgressSaveData.CurrentVersion || snapshot.gold < 0 ||
            snapshot.upgrades == null || snapshot.statBonuses == null)
            return false;

        var loadedLevels = new Dictionary<string, int>();
        foreach (var upgrade in snapshot.upgrades)
        {
            if (string.IsNullOrWhiteSpace(upgrade.id) || upgrade.level < 1 ||
                !loadedLevels.TryAdd(upgrade.id, upgrade.level))
                return false;
        }

        var loadedBonuses = new Dictionary<UpgradeType, float>();
        foreach (var stat in snapshot.statBonuses)
        {
            if (!Enum.IsDefined(typeof(UpgradeType), stat.type) || stat.amount <= 0f ||
                float.IsNaN(stat.amount) || float.IsInfinity(stat.amount) ||
                !loadedBonuses.TryAdd(stat.type, stat.amount))
                return false;
        }

        Gold = snapshot.gold;
        EquippedWeaponId = !string.IsNullOrEmpty(snapshot.equippedWeaponId) && loadedLevels.ContainsKey(snapshot.equippedWeaponId)
            ? snapshot.equippedWeaponId
            : string.Empty;
        upgradeLevels = loadedLevels;
        statBonuses = loadedBonuses;
        return true;
    }

    public static bool ResetProgress()
    {
        var empty = new ProgressSaveData { version = ProgressSaveData.CurrentVersion };
        if (!WriteSnapshot(empty))
            return false;

        TryApplySnapshot(empty);
        GoldChanged?.Invoke(Gold);
        return true;
    }
}
