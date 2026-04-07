using UnityEngine;
using System.Collections.Generic;
using System;

[CreateAssetMenu(fileName = "GameData", menuName = "Game/GameData")]
public class GameData : ScriptableObject
{
    public event Action<int, int> OnScoreChanged;

    [Header("Session")]
    public float lifeTime;
    public int trashCollected;
    public int objectiveCompleted;
    public int totalScore;
    public int coin;
    public string deathCause;

    [Header("Archive - Status Seen (Sudah Dilihat)")]
    public List<string> seenArchiveEntries = new List<string>();

    [Header("Archive - Sampah")]
    public List<string> discoveredTrash = new List<string>();
    public List<string> destroyedTrash = new List<string>();

    [Header("Archive - Musuh")]
    public List<string> discoveredEnemies = new List<string>();
    public List<string> defeatedEnemies = new List<string>();

    [Header("Settings")]
    public float scorePerCoin = 100f;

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

    public void AddScore(int amount)
    {
        totalScore += amount;
        coin = Mathf.FloorToInt(totalScore / scorePerCoin);
        NotifyScoreChanged();
    }

    private void NotifyScoreChanged()
    {
        OnScoreChanged?.Invoke(totalScore, coin);
    }

    public string GetFormattedLifeTime()
    {
        int minutes = Mathf.FloorToInt(lifeTime / 60f);
        int seconds = Mathf.FloorToInt(lifeTime % 60f);
        return $"{minutes:00}:{seconds:00}";
    }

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

    // Archive methods
    public void DiscoverTrash(string trashName)
    {
        if (!discoveredTrash.Contains(trashName))
        {
            discoveredTrash.Add(trashName);
            SaveSystem.SaveArchiveProgress(this);
        }
    }

    public void DestroyTrash(string trashName)
    {
        bool changed = false;

        DiscoverTrash(trashName);
        if (!destroyedTrash.Contains(trashName))
        {
            destroyedTrash.Add(trashName);
            changed = true;
        }

        if (changed)
            SaveSystem.SaveArchiveProgress(this);
    }

    public void DiscoverEnemy(string enemyName)
    {
        if (!discoveredEnemies.Contains(enemyName))
        {
            discoveredEnemies.Add(enemyName);
            SaveSystem.SaveArchiveProgress(this);
        }
    }

    public void DefeatEnemy(string enemyName)
    {
        bool changed = false;

        DiscoverEnemy(enemyName);
        if (!defeatedEnemies.Contains(enemyName))
        {
            defeatedEnemies.Add(enemyName);
            changed = true;
        }

        if (changed)
            SaveSystem.SaveArchiveProgress(this);
    }
}
