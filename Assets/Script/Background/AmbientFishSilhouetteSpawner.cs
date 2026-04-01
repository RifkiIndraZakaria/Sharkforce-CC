using System.Collections;
using UnityEngine;

public class AmbientFishSilhouetteSpawner : MonoBehaviour
{
    private enum TravelDirection
    {
        LeftToRight,
        RightToLeft,
        Random
    }

    [Header("Prefabs")]
    [SerializeField] private GameObject[] fishPrefabs;
    [SerializeField] private Transform spawnParent;

    [Header("Spawn Timing")]
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private float firstSpawnDelay = 0f;
    [SerializeField] private float spawnIntervalMin = 2f;
    [SerializeField] private float spawnIntervalMax = 5f;

    [Header("Area")]
    [SerializeField] private float centerY = 0f;
    [SerializeField] private float spawnOffsetX = 14f;
    [SerializeField] private float randomYMin = -3f;
    [SerializeField] private float randomYMax = 3f;

    [Header("Movement")]
    [SerializeField] private TravelDirection directionMode = TravelDirection.Random;
    [SerializeField] private float speedMin = 0.8f;
    [SerializeField] private float speedMax = 2.5f;
    [SerializeField] private float extraLifetimePadding = 2f;
    [SerializeField] private float bobAmplitudeMin = 0.05f;
    [SerializeField] private float bobAmplitudeMax = 0.25f;
    [SerializeField] private float bobFrequencyMin = 0.8f;
    [SerializeField] private float bobFrequencyMax = 1.8f;

    [Header("Scale & Depth")]
    [SerializeField] private float scaleMin = 0.6f;
    [SerializeField] private float scaleMax = 1.8f;
    [SerializeField] private int sortingOrderMin = -10;
    [SerializeField] private int sortingOrderMax = -1;

    [Header("Fade")]
    [SerializeField] private float fadeInDuration = 0.8f;
    [SerializeField] private float fadeOutDuration = 0.8f;

    [Header("Variation")]
    [SerializeField] private bool randomizeRotation = false;
    [SerializeField] private float rotationMin = -8f;
    [SerializeField] private float rotationMax = 8f;

    [Header("Group Spawn")]
    [SerializeField] private bool allowGroupSpawn = true;
    [SerializeField] private int groupCountMin = 1;
    [SerializeField] private int groupCountMax = 3;
    [SerializeField] private float groupSpacingXMin = 0.6f;
    [SerializeField] private float groupSpacingXMax = 1.4f;
    [SerializeField] private float groupSpacingYMin = -0.25f;
    [SerializeField] private float groupSpacingYMax = 0.25f;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;

    private Coroutine spawnRoutine;

    private void Start()
    {
        if (spawnOnStart)
            StartSpawning();
    }

    public void StartSpawning()
    {
        if (spawnRoutine != null)
            StopCoroutine(spawnRoutine);

        spawnRoutine = StartCoroutine(SpawnRoutine());
    }

    public void StopSpawning()
    {
        if (spawnRoutine == null)
            return;

        StopCoroutine(spawnRoutine);
        spawnRoutine = null;
    }

    public void SpawnNow()
    {
        if (fishPrefabs == null || fishPrefabs.Length == 0)
        {
            Debug.LogWarning("[AmbientFishSilhouetteSpawner] fishPrefabs belum diisi.", this);
            return;
        }

        bool movesRight = ResolveDirection();
        int groupCount = allowGroupSpawn
            ? Random.Range(Mathf.Min(groupCountMin, groupCountMax), Mathf.Max(groupCountMin, groupCountMax) + 1)
            : 1;

        float baseSpawnX = transform.position.x + (movesRight ? -spawnOffsetX : spawnOffsetX);
        float baseSpawnY = centerY + Random.Range(randomYMin, randomYMax);
        float xSign = movesRight ? -1f : 1f;

        for (int i = 0; i < groupCount; i++)
        {
            float offsetX = i * Random.Range(groupSpacingXMin, groupSpacingXMax) * xSign;
            float offsetY = Random.Range(groupSpacingYMin, groupSpacingYMax);
            Vector3 spawnPosition = new Vector3(baseSpawnX + offsetX, baseSpawnY + offsetY, transform.position.z);
            SpawnSingleFish(spawnPosition, movesRight);
        }
    }

    private IEnumerator SpawnRoutine()
    {
        if (firstSpawnDelay > 0f)
            yield return new WaitForSeconds(firstSpawnDelay);

        while (true)
        {
            SpawnNow();

            float wait = Random.Range(
                Mathf.Min(spawnIntervalMin, spawnIntervalMax),
                Mathf.Max(spawnIntervalMin, spawnIntervalMax));

            yield return new WaitForSeconds(wait);
        }
    }

    private bool ResolveDirection()
    {
        return directionMode switch
        {
            TravelDirection.LeftToRight => true,
            TravelDirection.RightToLeft => false,
            _ => Random.value > 0.5f
        };
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos)
            return;

        Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.35f);

        Vector3 left = new Vector3(transform.position.x - spawnOffsetX, centerY + randomYMin, transform.position.z);
        Vector3 right = new Vector3(transform.position.x + spawnOffsetX, centerY + randomYMax, transform.position.z);
        Vector3 center = new Vector3(transform.position.x, centerY + (randomYMin + randomYMax) * 0.5f, transform.position.z);
        Vector3 size = new Vector3(spawnOffsetX * 2f, Mathf.Abs(randomYMax - randomYMin), 0f);

        Gizmos.DrawWireCube(center, size);
        Gizmos.DrawSphere(left, 0.15f);
        Gizmos.DrawSphere(right, 0.15f);
    }

    private void SpawnSingleFish(Vector3 spawnPosition, bool movesRight)
    {
        GameObject prefab = fishPrefabs[Random.Range(0, fishPrefabs.Length)];
        if (prefab == null)
            return;

        Transform parent = spawnParent != null ? spawnParent : null;
        GameObject instance = Instantiate(prefab, spawnPosition, Quaternion.identity, parent);

        if (randomizeRotation)
            instance.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(rotationMin, rotationMax));

        var silhouette = instance.GetComponent<AmbientFishSilhouette>();
        if (silhouette == null)
            silhouette = instance.AddComponent<AmbientFishSilhouette>();

        float speed = Random.Range(Mathf.Min(speedMin, speedMax), Mathf.Max(speedMin, speedMax));
        float scale = Random.Range(Mathf.Min(scaleMin, scaleMax), Mathf.Max(scaleMin, scaleMax));
        float bobAmplitude = Random.Range(Mathf.Min(bobAmplitudeMin, bobAmplitudeMax), Mathf.Max(bobAmplitudeMin, bobAmplitudeMax));
        float bobFrequency = Random.Range(Mathf.Min(bobFrequencyMin, bobFrequencyMax), Mathf.Max(bobFrequencyMin, bobFrequencyMax));
        int sortingOrder = Random.Range(Mathf.Min(sortingOrderMin, sortingOrderMax), Mathf.Max(sortingOrderMin, sortingOrderMax) + 1);
        float travelDistance = spawnOffsetX * 2f + Mathf.Abs(spawnPosition.x - transform.position.x);
        float lifetime = travelDistance / Mathf.Max(0.1f, speed) + extraLifetimePadding;
        Vector2 direction = movesRight ? Vector2.right : Vector2.left;

        silhouette.Initialize(
            direction,
            speed,
            lifetime,
            scale,
            sortingOrder,
            fadeInDuration,
            fadeOutDuration,
            bobAmplitude,
            bobFrequency);
    }
}
