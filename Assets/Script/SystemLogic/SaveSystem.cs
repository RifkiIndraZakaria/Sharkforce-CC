using UnityEngine;
using System.IO;

/// <summary>
/// SaveSystem — Semua operasi baca/tulis disk untuk progress game.
///
/// DUA FILE SAVE:
///   • mapProgress.json   — progress level, koin, upgrade (MapProgressData)
///   • archiveProgress.json — daftar trash/enemy yang ditemukan (GameData)
///
/// FLAG (PlayerPrefs):
///   • TUT_DONE_xxx       — tutorial sudah dimainkan
///   • __registered_bool_flags__ — daftar semua key flag agar bisa dihapus sekaligus
/// </summary>
public static class SaveSystem
{
    private const string RegisteredFlagsKey = "__registered_bool_flags__";

    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "mapProgress.json");

    private static string ArchiveSavePath =>
        Path.Combine(Application.persistentDataPath, "archiveProgress.json");

    // ══════════════════════════════════════════
    // PROGRESS SAVE / LOAD
    // ══════════════════════════════════════════

    public static void SaveProgress(MapProgressData data)
    {
        if (data == null)
        {
            Debug.LogError("[SaveSystem] SaveProgress: data null!");
            return;
        }
        SaveData saveData = new SaveData(data);
        JsonFileStorage.TryWriteJson(SavePath, saveData, "progress");
    }

    public static void LoadProgress(MapProgressData data)
    {
        if (data == null)
        {
            Debug.LogError("[SaveSystem] LoadProgress: data null!");
            return;
        }

        if (!File.Exists(SavePath))
        {
            Debug.Log("[SaveSystem] File save tidak ditemukan, pakai default.");
            return;
        }

        if (!JsonFileStorage.TryReadJson(SavePath, "progress", out SaveData saveData))
            return;

        // Terapkan level progress
        if (saveData.levelProgresses != null)
        {
            foreach (var saved in saveData.levelProgresses)
            {
                if (saved == null || string.IsNullOrEmpty(saved.levelName)) continue;

                var p = data.GetProgress(saved.levelName);
                if (p == null) continue;

                p.isUnlocked = saved.isUnlocked;
                p.isCompleted = saved.isCompleted;
                p.bestScore = saved.bestScore;
                p.playCount = saved.playCount;
            }
        }

        data.totalTrashCollected = saveData.totalTrashCollected;
        data.totalCoin = saveData.totalCoin;
        data.totalScoreAllTime = saveData.totalScoreAllTime;
        data.attackUpgradeLevel = saveData.attackUpgradeLevel;
        data.speedUpgradeLevel = saveData.speedUpgradeLevel;
        data.durabilityUpgradeLevel = saveData.durabilityUpgradeLevel;

        Debug.Log($"[SaveSystem] Progress dimuat. Koin: {data.totalCoin}, Trash: {data.totalTrashCollected}");
    }

    public static void DeleteSave()
    {
        JsonFileStorage.DeleteFileIfExists(SavePath, "save");

        PlayerPrefs.DeleteKey("LastCompletedLevel");
        PlayerPrefs.DeleteKey("LastCompletedScene");
        PlayerPrefs.DeleteKey("LastScore");
        PlayerPrefs.DeleteKey("LastTrash");
        PlayerPrefs.Save();

        Debug.Log("[SaveSystem] Save dihapus.");
    }

    // ══════════════════════════════════════════
    // ARCHIVE SAVE / LOAD
    // ══════════════════════════════════════════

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
            Debug.Log("[SaveSystem] File archive save tidak ditemukan, pakai default.");
            return;
        }

        if (!JsonFileStorage.TryReadJson(ArchiveSavePath, "archive progress", out ArchiveSaveData saveData))
            return;

        if (saveData.discoveredTrash != null) data.discoveredTrash.AddRange(saveData.discoveredTrash);
        if (saveData.destroyedTrash != null) data.destroyedTrash.AddRange(saveData.destroyedTrash);
        if (saveData.discoveredEnemies != null) data.discoveredEnemies.AddRange(saveData.discoveredEnemies);
        if (saveData.defeatedEnemies != null) data.defeatedEnemies.AddRange(saveData.defeatedEnemies);
        if (saveData.seenArchiveEntries != null) data.seenArchiveEntries.AddRange(saveData.seenArchiveEntries);

        Debug.Log("[SaveSystem] Archive progress dimuat.");
    }

    public static void DeleteArchiveSave()
    {
        JsonFileStorage.DeleteFileIfExists(ArchiveSavePath, "archive save");
        Debug.Log("[SaveSystem] Archive save dihapus.");
    }

    // ══════════════════════════════════════════
    // BOOL FLAGS (PlayerPrefs)
    // ══════════════════════════════════════════

    public static bool GetBoolFlag(string key, bool defaultValue = false)
    {
        RegisterFlagKey(key);
        return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;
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
        foreach (string flag in GetRegisteredFlagKeys())
        {
            if (!string.IsNullOrWhiteSpace(flag))
                PlayerPrefs.DeleteKey(flag);
        }

        PlayerPrefs.DeleteKey(RegisteredFlagsKey);
        PlayerPrefs.Save();
        Debug.Log("[SaveSystem] Semua flag dihapus.");
    }

    private static void RegisterFlagKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key == RegisteredFlagsKey) return;

        string[] registered = GetRegisteredFlagKeys();
        foreach (string r in registered)
            if (r == key) return;

        string existing = PlayerPrefs.GetString(RegisteredFlagsKey, "");
        string updated = string.IsNullOrWhiteSpace(existing) ? key : existing + "|" + key;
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

// ══════════════════════════════════════════
// DATA STRUCTURES
// ══════════════════════════════════════════

[System.Serializable]
public class SaveData
{
    public int totalTrashCollected;
    public int totalCoin;
    public int totalScoreAllTime;       // baru — total skor semua waktu
    public int attackUpgradeLevel;
    public int speedUpgradeLevel;
    public int durabilityUpgradeLevel;
    public LevelSaveData[] levelProgresses;

    public SaveData() { }

    public SaveData(MapProgressData data)
    {
        totalTrashCollected = data.totalTrashCollected;
        totalCoin = data.totalCoin;
        totalScoreAllTime = data.totalScoreAllTime;
        attackUpgradeLevel = data.attackUpgradeLevel;
        speedUpgradeLevel = data.speedUpgradeLevel;
        durabilityUpgradeLevel = data.durabilityUpgradeLevel;

        levelProgresses = new LevelSaveData[data.levelProgresses.Count];
        for (int i = 0; i < data.levelProgresses.Count; i++)
        {
            var p = data.levelProgresses[i];
            levelProgresses[i] = new LevelSaveData
            {
                levelName = p.level != null ? p.level.levelName : "",
                isUnlocked = p.isUnlocked,
                isCompleted = p.isCompleted,
                bestScore = p.bestScore,
                playCount = p.playCount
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
    public int playCount;   // baru — berapa kali dimainkan
}

[System.Serializable]
public class ArchiveSaveData
{
    public string[] discoveredTrash;
    public string[] destroyedTrash;
    public string[] discoveredEnemies;
    public string[] defeatedEnemies;
    public string[] seenArchiveEntries;

    public ArchiveSaveData() { }

    public ArchiveSaveData(GameData data)
    {
        discoveredTrash = data.discoveredTrash.ToArray();
        destroyedTrash = data.destroyedTrash.ToArray();
        discoveredEnemies = data.discoveredEnemies.ToArray();
        defeatedEnemies = data.defeatedEnemies.ToArray();
        seenArchiveEntries = data.seenArchiveEntries.ToArray();
    }
}
