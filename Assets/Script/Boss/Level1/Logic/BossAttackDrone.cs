using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BossAttackDrone : MonoBehaviour
{
    // ──────────────────────────────────────────
    // Inspector
    // ──────────────────────────────────────────

    [Header("Prefab & Spawn")]
    [Tooltip("Prefab drone (ada script BossDrone).")]
    [SerializeField] private GameObject dronePrefab;

    [Tooltip("Titik keluar drone di body boss. " +
             "Buat child Transform di boss dan drag ke sini.")]
    [SerializeField] private Transform droneSpawnPoint;

    [Header("Interval Peluncuran")]
    [Tooltip("Jeda antar gelombang drone (detik) di fase 1.")]
    [SerializeField] private float dispatchInterval_Phase1 = 12f;

    [Tooltip("Jeda antar gelombang drone di fase 2 (lebih sering).")]
    [SerializeField] private float dispatchInterval_Phase2 = 9f;

    [Tooltip("Jeda antar gelombang drone di fase 3 (paling sering).")]
    [SerializeField] private float dispatchInterval_Phase3 = 6f;

    [Tooltip("Jeda awal sebelum drone pertama keluar setelah battle mulai.")]
    [SerializeField] private float firstDispatchDelay = 5f;

    [Header("Jumlah Drone per Gelombang")]
    [Tooltip("Jumlah drone fase 1.")]
    [SerializeField] private int droneCount_Phase1 = 1;

    [Tooltip("Jumlah drone fase 2.")]
    [SerializeField] private int droneCount_Phase2 = 2;

    [Tooltip("Jumlah drone fase 3.")]
    [SerializeField] private int droneCount_Phase3 = 3;

    [Tooltip("Jeda antar drone dalam satu gelombang (detik).")]
    [SerializeField] private float intraWaveInterval = 0.4f;

    [Header("Batas Drone Aktif")]
    [Tooltip("Maksimal drone yang boleh hidup bersamaan. " +
             "Gelombang baru tidak keluar jika batas sudah tercapai.")]
    [SerializeField] private int maxActiveDrones = 4;

    [Header("Audio")]
    [SerializeField] private AudioClip sfxLaunch;  // suara saat drone keluar dari boss
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 18f;

    // ──────────────────────────────────────────
    // Private State
    // ──────────────────────────────────────────

    private BossHealth bossHealth;
    private Coroutine dispatchLoopCoroutine;
    private List<BossDrone> activeDrones = new List<BossDrone>();
    private bool isLoopRunning = false;
    private bool isCoreCharging = false;

    // ──────────────────────────────────────────
    // Public API
    // ──────────────────────────────────────────

    /// <summary>
    /// Mulai loop pengiriman drone secara independen.
    /// Dipanggil dari BossManager.StartBattle().
    /// </summary>
    public void StartDroneLoop(BossHealth health)
    {
        //Debug.Log("1. StartDroneLoop dipanggil oleh BossManager!");

        if (isLoopRunning) return;

        bossHealth = health;
        isLoopRunning = true;

        if (dispatchLoopCoroutine != null)
            StopCoroutine(dispatchLoopCoroutine);

        dispatchLoopCoroutine = StartCoroutine(DroneDispatchLoop());
    }

    /// <summary>
    /// Hentikan loop. Dipanggil saat boss mati atau player mati.
    /// </summary>
    public void StopDroneLoop()
    {
        isLoopRunning = false;

        if (dispatchLoopCoroutine != null)
        {
            StopCoroutine(dispatchLoopCoroutine);
            dispatchLoopCoroutine = null;
        }
    }

    /// <summary>
    /// Ledakkan + hancurkan semua drone yang masih hidup.
    /// Dipanggil saat boss mati agar tidak ada drone nyasar.
    /// </summary>
    public void DestroyAllDrones()
    {
        // Bersihkan null reference dulu
        activeDrones.RemoveAll(d => d == null);

        foreach (var drone in activeDrones)
        {
            if (drone != null)
                drone.Explode();
        }

        activeDrones.Clear();
    }

    // ──────────────────────────────────────────
    // Loop Utama
    // ──────────────────────────────────────────

    private IEnumerator DroneDispatchLoop()
    {
        // Jeda awal agar tidak langsung keluar saat battle baru mulai
        yield return new WaitForSeconds(firstDispatchDelay);

        while (isLoopRunning && bossHealth != null && !bossHealth.IsDead)
        {
            // Bersihkan referensi drone yang sudah mati
            activeDrones.RemoveAll(d => d == null);

            // Jangan keluarkan drone baru jika sudah mencapai batas
            if (activeDrones.Count < maxActiveDrones)
                yield return StartCoroutine(DispatchWave());

            // Tentukan interval berdasarkan fase saat ini
            float interval = bossHealth.Phase switch
            {
                2 => dispatchInterval_Phase2,
                3 => dispatchInterval_Phase3,
                _ => dispatchInterval_Phase1
            };

            yield return new WaitForSeconds(interval);
        }
    }

    // ──────────────────────────────────────────
    // Spawn Gelombang
    // ──────────────────────────────────────────

    private IEnumerator DispatchWave()
    {
        int count = bossHealth.Phase switch
        {
            2 => droneCount_Phase2,
            3 => droneCount_Phase3,
            _ => droneCount_Phase1
        };

        for (int i = 0; i < count; i++)
        {
            // Cek batas aktif sebelum spawn tiap drone
            activeDrones.RemoveAll(d => d == null);
            if (activeDrones.Count >= maxActiveDrones) break;

            SpawnDrone();

            // Jeda singkat antar drone dalam satu gelombang
            if (i < count - 1)
                yield return new WaitForSeconds(intraWaveInterval);
        }
    }

    // UPDATE fungsi SpawnDrone() agar drone yang BARU SPAWN saat core terbuka langsung marah
    private void SpawnDrone()
    {
        if (dronePrefab == null) return;

        Vector3 spawnPos = droneSpawnPoint != null ? droneSpawnPoint.position : transform.position;
        PlayConfiguredSfx(sfxLaunch, spawnPos);

        GameObject go = Instantiate(dronePrefab, spawnPos, Quaternion.identity);
        BossDrone drone = go.GetComponent<BossDrone>();

        if (drone != null)
        {
            activeDrones.Add(drone);
            // Jika core sedang charging saat drone ini lahir, langsung marahkan!
            if (isCoreCharging) drone.SetEnrage(true);
        }
    }

    // Tambahkan fungsi baru ini untuk dipanggil oleh BossCore
    public void SetDronesEnraged(bool enraged)
    {
        isCoreCharging = enraged;
        activeDrones.RemoveAll(d => d == null);

        // Ubah status semua drone yang sedang hidup
        foreach (var drone in activeDrones)
        {
            drone.SetEnrage(enraged);
        }
    }

    // ──────────────────────────────────────────
    // Cleanup
    // ──────────────────────────────────────────

    private void OnDestroy()
    {
        StopDroneLoop();
    }

    private void PlayConfiguredSfx(AudioClip clip, Vector3? worldPosition = null)
    {
        if (clip == null || SoundManager.Instance == null)
            return;

        if (!useDistanceBasedSfx)
        {
            SoundManager.Instance.PlaySFX(clip);
            return;
        }

        SoundManager.Instance.PlayWorldSFX(
            clip,
            worldPosition ?? transform.position,
            1f,
            sfxMinDistance,
            sfxMaxDistance);
    }
}
