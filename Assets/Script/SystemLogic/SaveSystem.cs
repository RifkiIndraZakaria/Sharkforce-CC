using UnityEngine;
using System.IO;

public static class SaveSystem
{
    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "mapProgress.json");

    // ==============================
    // Save
    // ==============================

    public static void SaveProgress(MapProgressData data)
    {
        try
        {
            SaveData saveData = new SaveData(data);
            string json = JsonUtility.ToJson(saveData, true);
            File.WriteAllText(SavePath, json);
            Debug.Log("Progress disimpan: " + SavePath);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Gagal menyimpan progress: {e.Message}");
        }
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

        try
        {
            string json = File.ReadAllText(SavePath);
            SaveData saveData = JsonUtility.FromJson<SaveData>(json);

            if (saveData == null)
            {
                Debug.LogWarning("[SaveSystem] File save rusak atau format tidak valid.");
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
            Debug.Log("Progress dimuat");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Gagal memuat progress: {e.Message}");
        }
    }

    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
            Debug.Log("Save dihapus");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Gagal menghapus save: {e.Message}");
        }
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
    public LevelSaveData[] levelProgresses;

    public SaveData(MapProgressData data)
    {
        totalTrashCollected = data.totalTrashCollected;
        totalCoin = data.totalCoin;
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
