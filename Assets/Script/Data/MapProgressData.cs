using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MapProgressData",
                 menuName = "Game/Map/Map Progress Data")]
public class MapProgressData : ScriptableObject
{
    [System.Serializable]
    public class LevelProgress
    {
        public LevelData level;
        public bool isUnlocked;
        public bool isCompleted;
        public int bestScore;
    }

    public List<LevelProgress> levelProgresses = new List<LevelProgress>();
    public int totalTrashCollected; // untuk pojok kiri atas
    public int totalCoin; // akumulasi dari semua level

    public LevelProgress GetProgress(LevelData level)
    {
        foreach (var p in levelProgresses)
            if (p.level == level) return p;
        return null;
    }

    public bool IsUnlocked(LevelData level)
    {
        var p = GetProgress(level);
        return p != null && p.isUnlocked;
    }

    public bool IsCompleted(LevelData level)
    {
        var p = GetProgress(level);
        return p != null && p.isCompleted;
    }

    public int GetBestScore(LevelData level)
    {
        var p = GetProgress(level);
        return p != null ? p.bestScore : 0;
    }

    public void CompleteLevel(LevelData level, int score, int trashCount)
    {
        var p = GetProgress(level);
        if (p == null) return;

        p.isCompleted = true;
        totalTrashCollected += trashCount;

        // Hitung coin dari skor
        int coinEarned = Mathf.FloorToInt(score / 100f);
        totalCoin += coinEarned;

        if (score > p.bestScore)
            p.bestScore = score;

        foreach (var next in levelProgresses)
            if (next.level.requiredLevel == level)
                next.isUnlocked = true;
    }


    public void ResetProgress()
    {
        totalTrashCollected = 0;
        foreach (var p in levelProgresses)
        {
            p.isCompleted = false;
            p.bestScore = 0;
            p.isUnlocked = p.level.requiredLevel == null;
        }
    }

    // Cari progress berdasarkan nama level (untuk load dari JSON)
    public LevelProgress GetProgress(string levelName)
    {
        foreach (var p in levelProgresses)
            if (p.level != null && p.level.levelName == levelName)
                return p;
        return null;
    }

    public void Initialize()
    {
        foreach (var p in levelProgresses)
        {
            if (p.level == null) continue;
            if (p.level.requiredLevel == null)
                p.isUnlocked = true;
        }
    }

}