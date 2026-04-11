using UnityEngine;
using System.Collections.Generic;
using System;

/// <summary>
/// GameData — ScriptableObject untuk data SESI (satu kali main).
/// Data ini di-reset setiap StartSession() dipanggil oleh GameManager.
///
/// ARSITEKTUR SKOR & KOIN:
///   • totalScore  — skor kotor selama sesi ini (trash + objective)
///   • sessionCoin — koin yang DIPEROLEH dari sesi ini (totalScore / scorePerCoin)
///                   Ini BUKAN totalCoin persisten. Nilainya ditransfer ke
///                   MapProgressData.totalCoin saat level selesai.
///   • coin        — alias publik untuk sessionCoin (backward-compatible)
///
/// Data archive (discoveredTrash, dll) bersifat persisten dan dimuat
/// dari disk oleh SaveSystem.LoadArchiveProgress() saat game pertama jalan.
/// </summary>
[CreateAssetMenu(fileName = "GameData", menuName = "Game/GameData")]
public class GameData : ScriptableObject
{
    public event Action<int, int> OnScoreChanged;

    // ══════════════════════════════════════════
    // SESSION DATA (di-reset tiap StartSession)
    // ══════════════════════════════════════════

    [Header("Session")]
    public float lifeTime;
    public int trashCollected;
    public int objectiveCompleted;
    public int totalScore;

    /// <summary>
    /// Koin yang diperoleh dalam sesi ini (bukan total akumulasi).
    /// Dihitung ulang otomatis setiap AddScore().
    /// Ditransfer ke MapProgressData.totalCoin saat level selesai.
    /// </summary>
    [Tooltip("Koin yang diperoleh sesi ini. Bukan total persisten.")]
    public int coin;

    public string deathCause;

    // ══════════════════════════════════════════
    // PERSISTENT ARCHIVE DATA
    // ══════════════════════════════════════════

    [Header("Archive - Status Seen")]
    public List<string> seenArchiveEntries = new List<string>();

    [Header("Archive - Sampah")]
    public List<string> discoveredTrash = new List<string>();
    public List<string> destroyedTrash = new List<string>();

    [Header("Archive - Musuh")]
    public List<string> discoveredEnemies = new List<string>();
    public List<string> defeatedEnemies = new List<string>();

    // ══════════════════════════════════════════
    // SETTINGS
    // ══════════════════════════════════════════

    [Header("Settings")]
    [Tooltip("Berapa skor yang dibutuhkan untuk mendapat 1 koin. Harus sama dengan MapProgressData.")]
    public float scorePerCoin = 100f;

    // ══════════════════════════════════════════
    // SESSION CONTROL
    // ══════════════════════════════════════════

    /// <summary>Reset semua data sesi. Dipanggil oleh GameManager.StartSession().</summary>
    public void ResetSession()
    {
        lifeTime = 0f;
        trashCollected = 0;
        objectiveCompleted = 0;
        totalScore = 0;
        coin = 0;
        deathCause = "";

        NotifyScoreChanged();
    }

    // ══════════════════════════════════════════
    // SCORE
    // ══════════════════════════════════════════

    /// <summary>
    /// Tambahkan skor dan hitung ulang koin sesi.
    /// amount boleh negatif (untuk penalti), tapi totalScore tidak akan kurang dari 0.
    /// </summary>
    public void AddScore(int amount)
    {
        totalScore = Mathf.Max(0, totalScore + amount);
        coin = Mathf.FloorToInt(totalScore / Mathf.Max(1f, scorePerCoin));
        NotifyScoreChanged();
    }

    private void NotifyScoreChanged()
    {
        OnScoreChanged?.Invoke(totalScore, coin);
    }

    public int GetLifeTimeSeconds()
    {
        return Mathf.Max(0, Mathf.FloorToInt(lifeTime + 0.0001f));
    }

    public string GetFormattedLifeTime()
    {
        int totalSeconds = GetLifeTimeSeconds();
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }

    // ══════════════════════════════════════════
    // ARCHIVE
    // ══════════════════════════════════════════

    public void ResetArchiveProgress(bool saveAfterReset = true)
    {
        seenArchiveEntries.Clear();
        discoveredTrash.Clear();
        destroyedTrash.Clear();
        discoveredEnemies.Clear();
        defeatedEnemies.Clear();

        if (saveAfterReset)
            SaveSystem.SaveArchiveProgress(this);
    }

    public void DiscoverTrash(string trashName)
    {
        if (string.IsNullOrEmpty(trashName)) return;
        if (discoveredTrash.Contains(trashName)) return;

        discoveredTrash.Add(trashName);
        SaveSystem.SaveArchiveProgress(this);
    }

    public void DestroyTrash(string trashName)
    {
        if (string.IsNullOrEmpty(trashName)) return;

        DiscoverTrash(trashName);

        if (!destroyedTrash.Contains(trashName))
        {
            destroyedTrash.Add(trashName);
            SaveSystem.SaveArchiveProgress(this);
        }
    }

    public void DiscoverEnemy(string enemyId)
    {
        if (string.IsNullOrEmpty(enemyId)) return;
        if (discoveredEnemies.Contains(enemyId)) return;

        discoveredEnemies.Add(enemyId);
        SaveSystem.SaveArchiveProgress(this);
    }

    public void DefeatEnemy(string enemyId)
    {
        if (string.IsNullOrEmpty(enemyId)) return;

        DiscoverEnemy(enemyId);

        if (!defeatedEnemies.Contains(enemyId))
        {
            defeatedEnemies.Add(enemyId);
            SaveSystem.SaveArchiveProgress(this);
        }
    }
}
