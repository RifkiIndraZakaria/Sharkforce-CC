using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class TrashSpawnWeightTable
{
    private readonly Dictionary<GameObject, float> entries = new Dictionary<GameObject, float>();

    public IReadOnlyDictionary<GameObject, float> Entries => entries;
    public float TotalWeight { get; private set; }
    public bool IsEmpty => entries.Count == 0 || TotalWeight <= 0f;

    public void Rebuild(GameObject[] prefabs, Func<GameObject, float> weightSelector)
    {
        entries.Clear();
        TotalWeight = 0f;

        if (prefabs == null || weightSelector == null)
            return;

        foreach (var prefab in prefabs)
        {
            if (prefab == null)
                continue;

            float weight = Mathf.Max(0f, weightSelector(prefab));
            if (weight <= 0f)
                continue;

            entries[prefab] = weight;
            TotalWeight += weight;
        }
    }

    public GameObject SelectPrefab(GameObject[] prefabs)
    {
        if (prefabs == null || IsEmpty)
            return null;

        float randomValue = UnityEngine.Random.Range(0f, TotalWeight);
        float currentWeight = 0f;

        foreach (var prefab in prefabs)
        {
            if (prefab == null || !entries.TryGetValue(prefab, out float weight))
                continue;

            currentWeight += weight;
            if (randomValue <= currentWeight)
                return prefab;
        }

        return prefabs.Length > 0 ? prefabs[0] : null;
    }

    public float GetPercentage(GameObject prefab)
    {
        if (prefab == null || IsEmpty || !entries.TryGetValue(prefab, out float weight))
            return 0f;

        return (weight / TotalWeight) * 100f;
    }

    public Dictionary<string, float> GetSpawnChances()
    {
        var chances = new Dictionary<string, float>();

        if (IsEmpty)
            return chances;

        foreach (var kvp in entries)
            chances[kvp.Key.name] = GetPercentage(kvp.Key);

        return chances;
    }
}
