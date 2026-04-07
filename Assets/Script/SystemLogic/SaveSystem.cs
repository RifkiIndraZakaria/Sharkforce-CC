using UnityEngine;
using System.IO;

public static class SaveSystem
{
    private const string RegisteredFlagsKey = "__registered_bool_flags__";
    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "mapProgress.json");
    private static string ArchiveSavePath =>
        Path.Combine(Application.persistentDataPath, "archiveProgress.json");

    // ==============================
    // Save
    // ==============================

    public static void SaveProgress(MapProgressData data)
    {
        SaveData saveData = new SaveData(data);
        JsonFileStorage.TryWriteJson(SavePath, saveData, "progress");
    }

    // ==============================
    // Load
    // ==============================

    public static void LoadProgress(MapProgressData data)
    {
        if (!File.Exists(SavePath))
        {
            Debug.Log("File save tidak ditemukan, pakai default");
            return;
        }

        if (!JsonFileStorage.TryReadJson(SavePath, "progress", out SaveData saveData))
        {
            return;
        }

        // Terapkan data yang disimpan ke ScriptableObject
        foreach (var saved in saveData.levelProgresses)
        {
            var p = data.GetProgress(saved.levelName);
            if (p == null) continue;

            p.isUnlocked = saved.isUnlocked;
            p.isCompleted = saved.isCompleted;
            p.bestScore = saved.bestScore;
        }

        data.totalTrashCollected = saveData.totalTrashCollected;
        data.totalCoin = saveData.totalCoin;
        data.attackUpgradeLevel = saveData.attackUpgradeLevel;
        data.speedUpgradeLevel = saveData.speedUpgradeLevel;
        data.durabilityUpgradeLevel = saveData.durabilityUpgradeLevel;
        Debug.Log("Progress dimuat");
    }

    public static void DeleteSave()
    {
        JsonFileStorage.DeleteFileIfExists(SavePath, "save");

        PlayerPrefs.DeleteKey("LastCompletedLevel");
        PlayerPrefs.DeleteKey("LastScore");
        PlayerPrefs.DeleteKey("LastTrash");
        PlayerPrefs.Save();
        Debug.Log("Save dihapus");
    }

    public static void SaveArchiveProgress(GameData data)
    {
        if (data == null) return;

        ArchiveSaveData saveData = new ArchiveSaveData(data);
        JsonFileStorage.TryWriteJson(ArchiveSavePath, saveData, "archive progress");
    }

    public static void LoadArchiveProgress(GameData data)
    {
        if (data == null) return;

        data.ResetArchiveProgress(saveAfterReset: false);

        if (!File.Exists(ArchiveSavePath))
        {
            Debug.Log("File archive save tidak ditemukan, pakai default");
            return;
        }

        if (!JsonFileStorage.TryReadJson(ArchiveSavePath, "archive progress", out ArchiveSaveData saveData))
        {
            return;
        }

        if (saveData.discoveredTrash != null)
            data.discoveredTrash.AddRange(saveData.discoveredTrash);
        if (saveData.destroyedTrash != null)
            data.destroyedTrash.AddRange(saveData.destroyedTrash);
        if (saveData.discoveredEnemies != null)
            data.discoveredEnemies.AddRange(saveData.discoveredEnemies);
        if (saveData.defeatedEnemies != null)
            data.defeatedEnemies.AddRange(saveData.defeatedEnemies);
        if (saveData.seenArchiveEntries != null)
            data.seenArchiveEntries.AddRange(saveData.seenArchiveEntries);

        Debug.Log("Archive progress dimuat");
    }

    public static void DeleteArchiveSave()
    {
        JsonFileStorage.DeleteFileIfExists(ArchiveSavePath, "archive save");
        Debug.Log("Archive save dihapus");
    }

    public static bool GetBoolFlag(string key, bool defaultValue = false)
    {
        RegisterFlagKey(key);
        int defaultInt = defaultValue ? 1 : 0;
        return PlayerPrefs.GetInt(key, defaultInt) == 1;
    }

    public static void SetBoolFlag(string key, bool value)
    {
        RegisterFlagKey(key);
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void DeleteFlag(string key)
    {
        RegisterFlagKey(key);
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }

    public static void DeleteAllRegisteredFlags()
    {
        string[] registeredFlags = GetRegisteredFlagKeys();
        foreach (string flag in registeredFlags)
        {
            if (!string.IsNullOrWhiteSpace(flag))
                PlayerPrefs.DeleteKey(flag);
        }

        PlayerPrefs.DeleteKey(RegisteredFlagsKey);
        PlayerPrefs.Save();
        Debug.Log("Semua SceneRoute flag dihapus");
    }

    private static void RegisterFlagKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key == RegisteredFlagsKey)
            return;

        string[] registeredFlags = GetRegisteredFlagKeys();
        for (int i = 0; i < registeredFlags.Length; i++)
        {
            if (registeredFlags[i] == key)
                return;
        }

        string updated = string.IsNullOrWhiteSpace(PlayerPrefs.GetString(RegisteredFlagsKey, ""))
            ? key
            : PlayerPrefs.GetString(RegisteredFlagsKey) + "|" + key;

        PlayerPrefs.SetString(RegisteredFlagsKey, updated);
        PlayerPrefs.Save();
    }

    private static string[] GetRegisteredFlagKeys()
    {
        string raw = PlayerPrefs.GetString(RegisteredFlagsKey, "");
        return string.IsNullOrWhiteSpace(raw)
            ? System.Array.Empty<string>()
            : raw.Split('|');
    }
}

// ==============================
// Data struktur untuk JSON
// ==============================

[System.Serializable]
public class SaveData
{
    public int totalTrashCollected;
    public int totalCoin;
    public int attackUpgradeLevel;
    public int speedUpgradeLevel;
    public int durabilityUpgradeLevel;
    public LevelSaveData[] levelProgresses;

    public SaveData(MapProgressData data)
    {
        totalTrashCollected = data.totalTrashCollected;
        totalCoin = data.totalCoin;
        attackUpgradeLevel = data.attackUpgradeLevel;
        speedUpgradeLevel = data.speedUpgradeLevel;
        durabilityUpgradeLevel = data.durabilityUpgradeLevel;
        levelProgresses = new LevelSaveData[
                              data.levelProgresses.Count];

        for (int i = 0; i < data.levelProgresses.Count; i++)
        {
            var p = data.levelProgresses[i];
            levelProgresses[i] = new LevelSaveData
            {
                levelName = p.level != null ? p.level.levelName : "",
                isUnlocked = p.isUnlocked,
                isCompleted = p.isCompleted,
                bestScore = p.bestScore
            };
        }
    }
}

[System.Serializable]
public class LevelSaveData
{
    public string levelName;
    public bool isUnlocked;
    public bool isCompleted;
    public int bestScore;
}

[System.Serializable]
public class ArchiveSaveData
{
    public string[] discoveredTrash;
    public string[] destroyedTrash;
    public string[] discoveredEnemies;
    public string[] defeatedEnemies;
    public string[] seenArchiveEntries;

    public ArchiveSaveData(GameData data)
    {
        discoveredTrash = data.discoveredTrash.ToArray();
        destroyedTrash = data.destroyedTrash.ToArray();
        discoveredEnemies = data.discoveredEnemies.ToArray();
        defeatedEnemies = data.defeatedEnemies.ToArray();
        seenArchiveEntries = data.seenArchiveEntries.ToArray();
    }
}
