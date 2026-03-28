using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CrabSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject crabPrefab;

    [Header("Spawn Setting")]
    [SerializeField] private float firstSpawnDelay = 2f;    // jeda sebelum spawn pertama
    [SerializeField] private float respawnDelay = 5f;       // jeda sebelum spawn ulang
    [SerializeField] private int maxAlivePerPipe = 1;       // max kepiting hidup dari pipa ini

    [Header("Arah Patroli Awal")]
    [SerializeField] private bool startMovingRight = true;

    // Daftar kepiting yang sedang hidup dari spawner ini
    private List<CrabEnemy> aliveCrebs = new List<CrabEnemy>();
    //private bool isSpawning = false;

    private void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(firstSpawnDelay);

        while (true)
        {
            // Bersihkan referensi yang sudah null (kepiting mati)
            aliveCrebs.RemoveAll(c => c == null);

            if (aliveCrebs.Count < maxAlivePerPipe)
                SpawnCrab();

            yield return new WaitForSeconds(respawnDelay);
        }
    }

    private void SpawnCrab()
    {
        if (crabPrefab == null)
        {
            Debug.LogError("CrabSpawner: crabPrefab belum di-assign!", this);
            return;
        }

        GameObject go = Instantiate(crabPrefab, transform.position,
                                    Quaternion.identity);
        CrabEnemy crab = go.GetComponent<CrabEnemy>();

        if (crab != null)
        {
            // --- BARIS BARU: Kirimkan perintah arah ke kepiting ---
            crab.SetInitialDirection(startMovingRight);

            aliveCrebs.Add(crab);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.3f);

        // Tanda panah ke atas menunjukkan arah emerge
        Gizmos.DrawLine(transform.position,
                        transform.position + Vector3.up * 1.2f);
    }
}