using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class GameProgress
{
    public const string PistolWeaponId = "store.weapon.pistol";

    public static int Gold { get; private set; }
    public static string EquippedWeaponId { get; private set; } = PistolWeaponId;
    public static event Action<int> GoldChanged;
    public static event Action SaveStarted;
    public static event Action<bool> SaveFinished;

    static Dictionary<string, int> upgradeLevels = new();
    static Dictionary<(string WeaponId, UpgradeType Type), float> statBonuses = new();
    static ProgressSaveFile saveFile;

    static ProgressSaveFile SaveFile => saveFile ??=
        new ProgressSaveFile(Path.Combine(Application.persistentDataPath, "progress.json"));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        Gold = 0;
        EquippedWeaponId = PistolWeaponId;
        upgradeLevels.Clear();
        statBonuses.Clear();
        GoldChanged = null;
        SaveStarted = null;
        SaveFinished = null;
        saveFile = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadOnStartup() => Load();

    public static float GetStatBonus(UpgradeType type, string weaponId = null)
    {
        return statBonuses.TryGetValue((StatWeaponId(weaponId), type), out float bonus) ? bonus : 0f;
    }

    static string StatWeaponId(string weaponId) =>
        weaponId == PistolWeaponId ? string.Empty : weaponId ?? string.Empty;

    public static float GetWeaponStat(UpgradeType type, float baseValue, WeaponUpgradeData weapon)
    {
        float multiplier = weapon != null ? weapon.GetStatMultiplier(type) : 1f;
        return baseValue * multiplier + GetStatBonus(type, weapon != null ? weapon.Id : null);
    }

    public static bool OwnsWeapon(WeaponUpgradeData weapon)
    {
        return weapon == null || weapon.Id == PistolWeaponId || GetUpgradeLevel(weapon.Id) > 0;
    }

    public static bool IsUpgradeComplete(StoreUpgradeData data) =>
        data != null && data is not WeaponUpgradeData &&
        data.Type is (UpgradeType.Damage or UpgradeType.AttackSpeed or UpgradeType.Pierce) &&
        GetUpgradeLevel(data.Id) > 0;

    public static bool CanBuyUpgrade(StoreUpgradeData data)
    {
        if (data == null || !data.IsValid)
            return false;

        if (data is WeaponUpgradeData weapon)
            return EquippedWeaponId != weapon.Id && (OwnsWeapon(weapon) || Gold >= weapon.Cost);

        return !IsUpgradeComplete(data) && OwnsWeapon(data.TargetWeapon) && Gold >= data.Cost;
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
        return TryBuyUpgrade(id, cost, null, null, 0f);
    }

    public static bool BuyUpgrade(StoreUpgradeData data)
    {
        if (!CanBuyUpgrade(data))
            return false;

        return data is WeaponUpgradeData weapon
            ? BuyOrEquipWeapon(weapon)
            : TryBuyUpgrade(data.Id, data.Cost, data.Type, data.TargetWeapon, data.IncreasePerLevel);
    }

    static bool BuyOrEquipWeapon(WeaponUpgradeData weapon)
    {
        if (!OwnsWeapon(weapon))
        {
            Gold -= weapon.Cost;
            upgradeLevels[weapon.Id] = 1;
        }

        EquippedWeaponId = weapon.Id;
        SaveAndNotify();
        return true;
    }

    static bool TryBuyUpgrade(string id, int cost, UpgradeType? type, WeaponUpgradeData weapon, float increase)
    {
        if (string.IsNullOrWhiteSpace(id) || cost < 0 || Gold < cost)
            return false;

        int level = GetUpgradeLevel(id);
        string weaponId = StatWeaponId(weapon != null ? weapon.Id : null);
        float bonus = type.HasValue ? GetStatBonus(type.Value, weaponId) + increase : 0f;
        if (level == int.MaxValue || float.IsNaN(bonus) || float.IsInfinity(bonus))
            return false;

        Gold -= cost;
        upgradeLevels[id] = level + 1;
        if (type.HasValue)
            statBonuses[(weaponId, type.Value)] = bonus;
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
        foreach (var (stat, amount) in statBonuses)
            snapshot.statBonuses.Add(new SavedStatBonus { weaponId = stat.WeaponId, type = stat.Type, amount = amount });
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
        if (snapshot == null || snapshot.version < 1 || snapshot.version > ProgressSaveData.CurrentVersion || snapshot.gold < 0 ||
            snapshot.upgrades == null || snapshot.statBonuses == null)
            return false;

        var loadedLevels = new Dictionary<string, int>();
        foreach (var upgrade in snapshot.upgrades)
        {
            if (string.IsNullOrWhiteSpace(upgrade.id) || upgrade.level < 1 ||
                !loadedLevels.TryAdd(upgrade.id, upgrade.level))
                return false;
        }

        var loadedBonuses = new Dictionary<(string WeaponId, UpgradeType Type), float>();
        foreach (var stat in snapshot.statBonuses)
        {
            if (!Enum.IsDefined(typeof(UpgradeType), stat.type) || stat.amount <= 0f ||
                float.IsNaN(stat.amount) || float.IsInfinity(stat.amount) ||
                !loadedBonuses.TryAdd((StatWeaponId(stat.weaponId), stat.type), stat.amount))
                return false;
        }

        Gold = snapshot.gold;
        EquippedWeaponId = !string.IsNullOrEmpty(snapshot.equippedWeaponId) && loadedLevels.ContainsKey(snapshot.equippedWeaponId)
            ? snapshot.equippedWeaponId
            : PistolWeaponId;
        upgradeLevels = loadedLevels;
        statBonuses = loadedBonuses;
        return true;
    }

    public static bool ResetProgress()
    {
        var empty = new ProgressSaveData
        {
            version = ProgressSaveData.CurrentVersion,
            equippedWeaponId = PistolWeaponId
        };
        if (!WriteSnapshot(empty))
            return false;

        TryApplySnapshot(empty);
        GoldChanged?.Invoke(Gold);
        return true;
    }
}
