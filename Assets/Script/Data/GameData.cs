using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "GameData", menuName = "Game/GameData")]
public class GameData : ScriptableObject
{
    [Header("Session")]
    public float lifeTime;
    public int trashCollected;
    public int objectiveCompleted;
    public int totalScore;
    public int coin;
    public string deathCause;

    [Header("Archive — Sampah")]
    public List<string> discoveredTrash = new List<string>();
    public List<string> destroyedTrash = new List<string>();

    [Header("Archive — Musuh")]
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
    }

    public void AddScore(int amount)
    {
        totalScore += amount;
        coin = Mathf.FloorToInt(totalScore / scorePerCoin);
    }

    public string GetFormattedLifeTime()
    {
        int minutes = Mathf.FloorToInt(lifeTime / 60f);
        int seconds = Mathf.FloorToInt(lifeTime % 60f);
        return $"{minutes:00}:{seconds:00}";
    }

    // Archive methods
    public void DiscoverTrash(string trashName)
    {
        if (!discoveredTrash.Contains(trashName))
            discoveredTrash.Add(trashName);
    }

    public void DestroyTrash(string trashName)
    {
        DiscoverTrash(trashName);
        if (!destroyedTrash.Contains(trashName))
            destroyedTrash.Add(trashName);
    }

    public void DiscoverEnemy(string enemyName)
    {
        if (!discoveredEnemies.Contains(enemyName))
            discoveredEnemies.Add(enemyName);
    }

    public void DefeatEnemy(string enemyName)
    {
        DiscoverEnemy(enemyName);
        if (!defeatedEnemies.Contains(enemyName))
            defeatedEnemies.Add(enemyName);
    }
}
