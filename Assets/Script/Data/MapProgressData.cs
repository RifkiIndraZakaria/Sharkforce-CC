using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MapProgressData",
                 menuName = "Game/Map/Map Progress Data")]
public class MapProgressData : ScriptableObject
{
    public enum UpgradeType
    {
        Attack,
        Speed,
        Durability
    }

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
    public int attackUpgradeLevel;
    public int speedUpgradeLevel;
    public int durabilityUpgradeLevel;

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

        // 1. Simpan rekor skor tertinggi (Hanya untuk UI Bintang/Highscore)
        if (score > p.bestScore)
        {
            p.bestScore = score;
        }

        // 2. SISTEM KOIN BARU: Selalu tambahkan koin setiap kali selesai bermain
        // Asumsi nilai konversi: 100 skor = 1 koin (Sesuaikan dengan di GameData)
        int earnedCoins = Mathf.FloorToInt(score / 100f);

        if (earnedCoins > 0)
        {
            totalCoin += earnedCoins;
        }

        // 3. Unlock level berikutnya
        foreach (var next in levelProgresses)
        {
            if (next.level.requiredLevel == level)
            {
                next.isUnlocked = true;
            }
        }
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

        totalCoin = 0;
        totalTrashCollected = 0;
        attackUpgradeLevel = 0;
        speedUpgradeLevel = 0;
        durabilityUpgradeLevel = 0;
    }

    public int GetUpgradeLevel(UpgradeType type)
    {
        return type switch
        {
            UpgradeType.Attack => attackUpgradeLevel,
            UpgradeType.Speed => speedUpgradeLevel,
            UpgradeType.Durability => durabilityUpgradeLevel,
            _ => 0
        };
    }

    public void SetUpgradeLevel(UpgradeType type, int level)
    {
        int safeLevel = Mathf.Max(0, level);

        switch (type)
        {
            case UpgradeType.Attack:
                attackUpgradeLevel = safeLevel;
                break;
            case UpgradeType.Speed:
                speedUpgradeLevel = safeLevel;
                break;
            case UpgradeType.Durability:
                durabilityUpgradeLevel = safeLevel;
                break;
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
