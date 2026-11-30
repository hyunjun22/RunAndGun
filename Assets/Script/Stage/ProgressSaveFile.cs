using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
internal sealed class ProgressSaveData
{
    public const int CurrentVersion = 2;

    public int version;
    public int gold;
    public string equippedWeaponId;
    public List<SavedUpgrade> upgrades = new();
    public List<SavedStatBonus> statBonuses = new();
}

[Serializable]
internal struct SavedUpgrade
{
    public string id;
    public int level;
}

[Serializable]
internal struct SavedStatBonus
{
    public string weaponId;
    public UpgradeType type;
    public float amount;
}

internal sealed class ProgressSaveFile
{
    readonly string path;

    public ProgressSaveFile(string path)
    {
        this.path = path;
    }

    public bool TryRead(out ProgressSaveData data)
    {
        try
        {
            data = JsonUtility.FromJson<ProgressSaveData>(File.ReadAllText(path));
            return true;
        }
        catch (Exception error) when (error is FileNotFoundException || error is DirectoryNotFoundException)
        {
            data = new ProgressSaveData { version = ProgressSaveData.CurrentVersion };
            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
        {
            data = null;
            Debug.LogWarning($"저장 데이터를 불러오지 못했습니다. {error.Message}");
            return false;
        }
    }

    public bool TryWrite(ProgressSaveData data)
    {
        // Keep the previous save intact until the new snapshot is written completely.
        string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));

            if (File.Exists(path))
                File.Replace(temporaryPath, path, null);
            else
                File.Move(temporaryPath, path);

            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning($"진행 상황을 저장하지 못했습니다. {error.Message}");
            return false;
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"임시 저장 파일을 정리하지 못했습니다. {error.Message}");
            }
        }
    }
}
