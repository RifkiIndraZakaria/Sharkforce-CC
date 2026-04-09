using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// MapProgressData — ScriptableObject untuk data PERSISTEN lintas sesi.
/// Disimpan ke disk via SaveSystem.SaveProgress().
///
/// ALUR KOIN:
///   1. Pemain selesai level → GameManager.CompleteCurrentLevel() dipanggil
///   2. MapManager.OnLevelCompleted(level, score) dipanggil
///   3. MapProgressData.CompleteLevel(level, score, trash) dieksekusi
///   4. Koin dihitung: earnedCoins = score / scorePerCoin (parameter)
///   5. totalCoin += earnedCoins  (akumulasi persisten)
///   6. SaveSystem.SaveProgress() menyimpan ke disk
/// </summary>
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
        public int playCount;   // berapa kali level ini dimainkan (baru)
    }

    // ══════════════════════════════════════════
    // PERSISTENT FIELDS
    // ══════════════════════════════════════════

    public List<LevelProgress> levelProgresses = new List<LevelProgress>();

    [Tooltip("Total sampah yang dikumpulkan dari semua sesi.")]
    public int totalTrashCollected;

    [Tooltip("Total koin akumulasi dari semua sesi. Ini yang dipakai di UpgradeUI.")]
    public int totalCoin;

    [Tooltip("Total skor akumulasi dari semua sesi.")]
    public int totalScoreAllTime;

    public int attackUpgradeLevel;
    public int speedUpgradeLevel;
    public int durabilityUpgradeLevel;

    // ══════════════════════════════════════════
    // QUERY
    // ══════════════════════════════════════════

    public LevelProgress GetProgress(LevelData level)
    {
        if (level == null) return null;
        foreach (var p in levelProgresses)
            if (p.level == level) return p;
        return null;
    }

    /// <summary>Cari progress berdasarkan levelName (untuk load dari JSON).</summary>
    public LevelProgress GetProgress(string levelName)
    {
        if (string.IsNullOrEmpty(levelName)) return null;
        foreach (var p in levelProgresses)
            if (p.level != null && p.level.levelName == levelName)
                return p;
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

    // ══════════════════════════════════════════
    // LEVEL COMPLETION
    // ══════════════════════════════════════════

    /// <summary>
    /// Catat level selesai, update best score, tambah koin akumulasi,
    /// dan unlock level berikutnya.
    ///
    /// scorePerCoin harus diambil dari GameData.scorePerCoin agar konsisten.
    /// </summary>
    public void CompleteLevel(LevelData level, int score, int trashCount,
                              float scorePerCoin = 100f)
    {
        var p = GetProgress(level);
        if (p == null)
        {
            Debug.LogWarning($"[MapProgressData] LevelProgress untuk '{level?.levelName}' tidak ditemukan.");
            return;
        }

        p.isCompleted = true;
        p.playCount = Mathf.Max(1, p.playCount + 1);

        // Best score — hanya update jika lebih tinggi
        if (score > p.bestScore)
            p.bestScore = score;

        // Akumulasi global
        totalTrashCollected += Mathf.Max(0, trashCount);
        totalScoreAllTime += Mathf.Max(0, score);

        // Konversi skor ke koin menggunakan parameter scorePerCoin
        int earnedCoins = Mathf.FloorToInt(score / Mathf.Max(1f, scorePerCoin));
        if (earnedCoins > 0)
            totalCoin += earnedCoins;

        // Unlock level berikutnya
        UnlockNextLevels(level);
    }

    private void UnlockNextLevels(LevelData completedLevel)
    {
        foreach (var next in levelProgresses)
        {
            if (next == null || next.level == null) continue;
            if (next.level.requiredLevel == completedLevel)
                next.isUnlocked = true;
        }
    }

    // ══════════════════════════════════════════
    // UPGRADE
    // ══════════════════════════════════════════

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
            case UpgradeType.Attack: attackUpgradeLevel = safeLevel; break;
            case UpgradeType.Speed: speedUpgradeLevel = safeLevel; break;
            case UpgradeType.Durability: durabilityUpgradeLevel = safeLevel; break;
        }
    }

    // ══════════════════════════════════════════
    // RESET & INIT
    // ══════════════════════════════════════════

    /// <summary>Reset semua progress (dipanggil dari OptionUI atau MapManager).</summary>
    public void ResetProgress()
    {
        foreach (var p in levelProgresses)
        {
            if (p == null) continue;
            p.isCompleted = false;
            p.bestScore = 0;
            p.playCount = 0;
            p.isUnlocked = p.level != null && p.level.requiredLevel == null;
        }

        totalCoin = 0;
        totalTrashCollected = 0;
        totalScoreAllTime = 0;
        attackUpgradeLevel = 0;
        speedUpgradeLevel = 0;
        durabilityUpgradeLevel = 0;
    }

    /// <summary>
    /// Pastikan level pertama (tanpa requiredLevel) selalu terbuka.
    /// Dipanggil setelah LoadProgress() selesai.
    /// </summary>
    public void Initialize()
    {
        foreach (var p in levelProgresses)
        {
            if (p == null || p.level == null) continue;
            if (p.level.requiredLevel == null)
                p.isUnlocked = true;
        }
    }
}