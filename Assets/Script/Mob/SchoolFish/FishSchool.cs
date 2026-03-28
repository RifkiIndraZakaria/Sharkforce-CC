using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Mengelola kawanan ikan secara keseluruhan.
///
/// Cara kerja (KONSEP PENTING):
///   FishSchool adalah "titik pusat tak terlihat" yang mengembara pelan.
///   Setiap Fish individual akan mengikuti titik ini (cohesion).
///   Ketika player mendekat, semua ikan diberi perintah Scatter.
///
/// Setup di Unity:
///   1. Buat empty GameObject → pasang FishSchool.cs
///   2. Assign FishSchoolData di Inspector
///   3. Tempatkan di area yang ingin ada kawanan
/// </summary>
public class FishSchool : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private FishSchoolData data;

    [Header("Player — kosongkan, dicari otomatis")]
    [SerializeField] private Transform playerTransform;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;

    // ── State ──────────────────────────────────────────────────
    private readonly List<Fish> fishes = new List<Fish>();
    private Vector2 wanderTarget;
    private Vector2 spawnOrigin;    // titik asal pengembara
    private float wanderTimer;
    private bool isScattered = false;
    private float returnTimer;

    // ── Public API dibaca Fish ────────────────────────────────
    public Vector2 SchoolCenter => transform.position;
    public IReadOnlyList<Fish> Fishes => fishes;

    // ─────────────────────────────────────────────────────────

    private void Start()
    {
        spawnOrigin = transform.position;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (data == null)
        {
            Debug.LogError("[FishSchool] FishSchoolData belum di-assign!", this);
            return;
        }

        SpawnFishes();
        PickNewWanderTarget();
    }

    private void Update()
    {
        if (data == null) return;

        if (!isScattered)
        {
            CheckPlayerProximity();
            UpdateWander();
        }
        else
        {
            returnTimer -= Time.deltaTime;
            if (returnTimer <= 0f)
                ReturnToSchool();
        }
    }

    // ── Spawn ─────────────────────────────────────────────────

    private void SpawnFishes()
    {
        if (data.fishPrefab == null)
        {
            Debug.LogError("[FishSchool] fishPrefab belum di-assign!", this);
            return;
        }

        for (int i = 0; i < data.fishCount; i++)
        {
            // Random.insideUnitCircle = titik acak dalam lingkaran radius 1
            Vector2 offset = Random.insideUnitCircle * data.schoolRadius;
            Vector3 spawnPos = transform.position + (Vector3)offset;

            GameObject go = Instantiate(data.fishPrefab, spawnPos,
                                          Quaternion.identity, transform);
            Fish fish = go.GetComponent<Fish>();

            if (fish != null)
            {
                fish.Initialize(this, data);
                fishes.Add(fish);
            }
        }
    }

    // ── Wander ────────────────────────────────────────────────

    /// <summary>
    /// KONSEP: MoveTowards bergerak KONSTAN tanpa akselerasi.
    /// Berbeda dari Lerp yang semakin melambat mendekati target.
    /// Cocok untuk pusat kawanan yang ingin terasa "mantap".
    /// </summary>
    private void UpdateWander()
    {
        transform.position = Vector2.MoveTowards(
            transform.position, wanderTarget,
            data.wanderSpeed * Time.deltaTime);

        wanderTimer -= Time.deltaTime;

        if (Vector2.Distance(transform.position, wanderTarget) < 0.3f
            || wanderTimer <= 0f)
            PickNewWanderTarget();
    }

    private void PickNewWanderTarget()
    {
        wanderTarget = spawnOrigin + Random.insideUnitCircle * data.wanderRadius;
        wanderTimer = data.wanderChangeInterval;
    }

    // ── Scatter ───────────────────────────────────────────────

    private void CheckPlayerProximity()
    {
        if (playerTransform == null) return;

        if (Vector2.Distance(transform.position,
                             playerTransform.position) < data.scatterDetectRadius)
            Scatter();
    }

    private void Scatter()
    {
        isScattered = true;
        returnTimer = data.returnDelay;

        Vector2 threat = playerTransform != null
            ? (Vector2)playerTransform.position
            : SchoolCenter;

        foreach (Fish fish in fishes)
            if (fish != null) fish.OnScatter(threat);
    }

    private void ReturnToSchool()
    {
        isScattered = false;
        PickNewWanderTarget();

        foreach (Fish fish in fishes)
            if (fish != null) fish.OnReturn();
    }

    // ── Gizmos (hanya tampil di Scene View, bukan Game View) ──

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || data == null) return;

        // Lingkaran merah = radius trigger berpencar
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, data.scatterDetectRadius);

        // Lingkaran kuning = radius normal kawanan
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, data.schoolRadius);

        // Lingkaran biru = batas area pengembara
        Vector3 origin = Application.isPlaying ? (Vector3)spawnOrigin : transform.position;
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.2f);
        Gizmos.DrawWireSphere(origin, data.wanderRadius);

        // Garis ke target saat Play Mode
        if (Application.isPlaying)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, wanderTarget);
        }
    }
}
