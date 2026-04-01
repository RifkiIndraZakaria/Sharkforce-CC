using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrashSpawner : MonoBehaviour
{
    public enum SpawnPattern
    {
        Burst,
        DropRandomX,
        FixedPoints
    }

    [Header("General")]
    [SerializeField] private GameObject[] trashPrefabs;
    [SerializeField] private SpawnPattern spawnPattern = SpawnPattern.DropRandomX;
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private bool loopSpawn = true;
    [SerializeField] private float firstSpawnDelay = 0f;
    [SerializeField] private float spawnIntervalMin = 2f;
    [SerializeField] private float spawnIntervalMax = 4f;
    [SerializeField] private Transform spawnParent;

    [Header("Rarity Weights")]
    [SerializeField] private float commonWeight = 50f;
    [SerializeField] private float uncommonWeight = 30f;
    [SerializeField] private float rareWeight = 15f;
    [SerializeField] private float epicWeight = 4f;
    [SerializeField] private float legendaryWeight = 1f;
    [SerializeField] private bool debugSpawnLog = false;

    //[Header("Global Visual Variation Override")]
    //[Tooltip("Override scale variation dari data")]
    [SerializeField] private bool overrideScaleVariation = false;
    //[SerializeField] private float globalMinScale = 0.8f;
    //[SerializeField] private float globalMaxScale = 1.2f;

    [Header("Burst")]
    [SerializeField] private int burstCount = 3;
    [SerializeField] private float burstCenterAngle = 90f;
    [SerializeField] private float burstAngleWidth = 45f;
    [SerializeField] private float burstSpeed = 4f;

    [Header("Drop Random X")]
    [SerializeField] private int dropCount = 1;
    [SerializeField] private float dropXMin = -5f;
    [SerializeField] private float dropXMax = 5f;
    [SerializeField] private float dropY = 0f;

    [Header("Fixed Points")]
    [SerializeField] private Transform[] fixedSpawnPoints;
    [SerializeField] private bool spawnAllFixedPoints = true;
    [SerializeField] private int fixedSpawnCount = 1;

    private Coroutine spawnLoopCoroutine;
    private Dictionary<GameObject, float> spawnWeightCache = new Dictionary<GameObject, float>();
    private float totalSpawnWeight = 0f;

    private void Awake()
    {
        CalculateSpawnWeights();
    }

    private void Start()
    {
        if (spawnOnStart)
            StartSpawnLoop();
    }

    private void CalculateSpawnWeights()
    {
        spawnWeightCache.Clear();
        totalSpawnWeight = 0f;

        if (trashPrefabs == null || trashPrefabs.Length == 0) return;

        foreach (var prefab in trashPrefabs)
        {
            if (prefab == null) continue;

            float weight = GetPrefabWeight(prefab);
            spawnWeightCache[prefab] = weight;
            totalSpawnWeight += weight;
        }

        if (debugSpawnLog)
        {
            Debug.Log($"[TrashSpawner] Total spawn weight: {totalSpawnWeight}");
            foreach (var kvp in spawnWeightCache)
            {
                float chance = (kvp.Value / totalSpawnWeight) * 100f;
                var data = kvp.Key.GetComponent<DestructibleObject>()?.Data;
                string rarity = data?.rarity.ToString() ?? "Unknown";
                int variations = data?.spriteVariations.Count ?? 0;
                Debug.Log($"  - {kvp.Key.name} ({rarity}, {variations} sprites): {chance:F1}%");
            }
        }
    }

    private float GetPrefabWeight(GameObject prefab)
    {
        var destructible = prefab.GetComponent<DestructibleObject>();
        if (destructible != null)
        {
            var data = destructible.Data;
            if (data != null)
            {
                if (data.customSpawnWeight > 0f)
                    return data.customSpawnWeight;

                return GetRarityWeight(data.rarity);
            }
        }

        return commonWeight;
    }

    private float GetRarityWeight(TrashRarity rarity)
    {
        return rarity switch
        {
            TrashRarity.Common => commonWeight,
            TrashRarity.Uncommon => uncommonWeight,
            TrashRarity.Rare => rareWeight,
            TrashRarity.Epic => epicWeight,
            TrashRarity.Legendary => legendaryWeight,
            _ => commonWeight
        };
    }

    public void StartSpawnLoop()
    {
        if (spawnLoopCoroutine != null)
            StopCoroutine(spawnLoopCoroutine);

        spawnLoopCoroutine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawnLoop()
    {
        if (spawnLoopCoroutine == null) return;

        StopCoroutine(spawnLoopCoroutine);
        spawnLoopCoroutine = null;
    }

    public void SpawnNow()
    {
        if (trashPrefabs == null || trashPrefabs.Length == 0)
        {
            Debug.LogWarning("TrashSpawner: trashPrefabs belum di-assign.", this);
            return;
        }

        if (spawnWeightCache.Count == 0)
            CalculateSpawnWeights();

        switch (spawnPattern)
        {
            case SpawnPattern.Burst:
                SpawnBurst();
                break;
            case SpawnPattern.DropRandomX:
                SpawnDropRandomX();
                break;
            case SpawnPattern.FixedPoints:
                SpawnFixedPoints();
                break;
        }
    }

    private IEnumerator SpawnLoop()
    {
        if (firstSpawnDelay > 0f)
            yield return new WaitForSeconds(firstSpawnDelay);

        do
        {
            SpawnNow();

            if (!loopSpawn)
                break;

            float waitTime = Random.Range(
                Mathf.Min(spawnIntervalMin, spawnIntervalMax),
                Mathf.Max(spawnIntervalMin, spawnIntervalMax)
            );

            yield return new WaitForSeconds(waitTime);
        }
        while (true);

        spawnLoopCoroutine = null;
    }

    private void SpawnBurst()
    {
        int total = Mathf.Max(1, burstCount);

        for (int i = 0; i < total; i++)
        {
            float angle = burstCenterAngle;

            if (total > 1)
            {
                float step = burstAngleWidth / (total - 1);
                float startAngle = burstCenterAngle - burstAngleWidth * 0.5f;
                angle = startAngle + step * i;
            }

            Vector3 spawnPosition = transform.position;
            GameObject spawned = InstantiateWeightedTrash(spawnPosition);
            if (spawned == null) continue;

            Rigidbody2D rb = spawned.GetComponent<Rigidbody2D>();
            if (rb == null) continue;

            Vector2 direction = AngleToDirection(angle);
            rb.linearVelocity = direction * burstSpeed;
        }
    }

    private void SpawnDropRandomX()
    {
        int total = Mathf.Max(1, dropCount);

        for (int i = 0; i < total; i++)
        {
            float randomX = Random.Range(
                Mathf.Min(dropXMin, dropXMax),
                Mathf.Max(dropXMin, dropXMax)
            );

            Vector3 spawnPosition = new Vector3(
                transform.position.x + randomX,
                transform.position.y + dropY,
                transform.position.z
            );

            InstantiateWeightedTrash(spawnPosition);
        }
    }

    private void SpawnFixedPoints()
    {
        if (fixedSpawnPoints == null || fixedSpawnPoints.Length == 0)
        {
            Debug.LogWarning("TrashSpawner: fixedSpawnPoints kosong.", this);
            return;
        }

        if (spawnAllFixedPoints)
        {
            for (int i = 0; i < fixedSpawnPoints.Length; i++)
                SpawnAtFixedPointWeighted(fixedSpawnPoints[i]);

            return;
        }

        int total = Mathf.Clamp(fixedSpawnCount, 1, fixedSpawnPoints.Length);
        for (int i = 0; i < total; i++)
        {
            Transform point = fixedSpawnPoints[Random.Range(0, fixedSpawnPoints.Length)];
            SpawnAtFixedPointWeighted(point);
        }
    }

    private void SpawnAtFixedPointWeighted(Transform point)
    {
        if (point == null) return;
        InstantiateWeightedTrash(point.position);
    }

    private GameObject InstantiateWeightedTrash(Vector3 position)
    {
        if (trashPrefabs == null || trashPrefabs.Length == 0) return null;
        if (totalSpawnWeight <= 0f) return null;

        // Weighted Random Selection
        float randomValue = Random.Range(0f, totalSpawnWeight);
        float currentWeight = 0f;
        GameObject selectedPrefab = null;

        foreach (var prefab in trashPrefabs)
        {
            if (prefab == null) continue;
            if (!spawnWeightCache.TryGetValue(prefab, out float weight)) continue;

            currentWeight += weight;

            if (randomValue <= currentWeight)
            {
                selectedPrefab = prefab;
                break;
            }
        }

        if (selectedPrefab == null)
            selectedPrefab = trashPrefabs[0];

        // Spawn
        Transform parent = spawnParent != null ? spawnParent : null;
        GameObject spawned = Instantiate(selectedPrefab, position, Quaternion.identity, parent);

        // Apply global override jika diaktifkan
        if (overrideScaleVariation && spawned != null)
        {
            var destructible = spawned.GetComponent<DestructibleObject>();
            if (destructible != null)
            {
                // Force scale via SendMessage atau direct call
                // Note: Ini akan dioverride lagi oleh ApplyVisualVariations di Start()
                // Jadi kita perlu modifikasi data temporarily atau buat method khusus
            }
        }

        // Debug log
        if (debugSpawnLog && spawned != null)
        {
            var data = spawned.GetComponent<DestructibleObject>()?.Data;
            string rarityName = data?.rarity.ToString() ?? "Unknown";
            int spriteCount = data?.spriteVariations.Count ?? 0;
            Debug.Log($"[TrashSpawner] Spawned: {selectedPrefab.name} (Rarity: {rarityName}, Variations: {spriteCount})");
        }

        return spawned;
    }

    public void RefreshSpawnWeights()
    {
        CalculateSpawnWeights();
    }

    public Dictionary<string, float> GetSpawnChances()
    {
        var chances = new Dictionary<string, float>();
        if (totalSpawnWeight <= 0f) return chances;

        foreach (var kvp in spawnWeightCache)
        {
            float percentage = (kvp.Value / totalSpawnWeight) * 100f;
            chances[kvp.Key.name] = percentage;
        }

        return chances;
    }

    private Vector2 AngleToDirection(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)).normalized;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        switch (spawnPattern)
        {
            case SpawnPattern.Burst:
                DrawBurstGizmos();
                break;
            case SpawnPattern.DropRandomX:
                DrawDropGizmos();
                break;
            case SpawnPattern.FixedPoints:
                DrawFixedPointGizmos();
                break;
        }
    }

    private void DrawBurstGizmos()
    {
        Vector3 origin = transform.position;
        Vector2 centerDir = AngleToDirection(burstCenterAngle);
        Vector2 leftDir = AngleToDirection(burstCenterAngle - burstAngleWidth * 0.5f);
        Vector2 rightDir = AngleToDirection(burstCenterAngle + burstAngleWidth * 0.5f);

        Gizmos.DrawLine(origin, origin + (Vector3)centerDir * 2f);
        Gizmos.DrawLine(origin, origin + (Vector3)leftDir * 2f);
        Gizmos.DrawLine(origin, origin + (Vector3)rightDir * 2f);
    }

    private void DrawDropGizmos()
    {
        Vector3 left = new Vector3(
            transform.position.x + Mathf.Min(dropXMin, dropXMax),
            transform.position.y + dropY,
            transform.position.z
        );

        Vector3 right = new Vector3(
            transform.position.x + Mathf.Max(dropXMin, dropXMax),
            transform.position.y + dropY,
            transform.position.z
        );

        Gizmos.DrawLine(left, right);
        Gizmos.DrawSphere(left, 0.15f);
        Gizmos.DrawSphere(right, 0.15f);
    }

    private void DrawFixedPointGizmos()
    {
        if (fixedSpawnPoints == null) return;

        for (int i = 0; i < fixedSpawnPoints.Length; i++)
        {
            if (fixedSpawnPoints[i] == null) continue;
            Gizmos.DrawSphere(fixedSpawnPoints[i].position, 0.15f);
        }
    }
}