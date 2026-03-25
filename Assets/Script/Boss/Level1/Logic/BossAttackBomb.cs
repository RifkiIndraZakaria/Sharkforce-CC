using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BossAttackBomb : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject bombPrefab;

    [Header("Fase 2 — Lurus")]
    [SerializeField] private int phase2BombCount = 2;
    [SerializeField] private float phase2StartX = -6f; // mulai dari kiri
    [SerializeField] private float phase2EndX = 6f;  // sampai kanan
    [SerializeField] private float phase2DropY = -2f; // kedalaman jatuh
    [SerializeField] private float phase2Interval = 0.4f; // jeda antar bom

    [Header("Fase 3 — Acak")]
    [SerializeField] private int phase3BombCount = 4;
    [SerializeField] private float phase3MinX = -7f;
    [SerializeField] private float phase3MaxX = 7f;
    [SerializeField] private float phase3MinY = -5f;
    [SerializeField] private float phase3MaxY = -1f;
    [SerializeField] private float phase3Interval = 0.3f; // lebih cepat

    [Header("Warning")]
    [SerializeField] private float warningDuration = 1.2f;

    private Transform playerTransform;

    public void SetPlayer(Transform player)
    {
        playerTransform = player;
    }

    public IEnumerator ExecuteAttack(int phase)
    {
        if (phase == 2)
            yield return StartCoroutine(Phase2Pattern());
        else if (phase == 3)
            yield return StartCoroutine(Phase3Pattern());
    }

    // Fase 2 — lurus kiri ke kanan atau kanan ke kiri
    private IEnumerator Phase2Pattern()
    {
        // Tentukan arah secara acak
        bool leftToRight = Random.value > 0.5f;

        float startX = leftToRight ? phase2StartX : phase2EndX;
        float endX = leftToRight ? phase2EndX : phase2StartX;

        List<Vector3> positions = new List<Vector3>();

        // Hitung posisi setiap bom secara merata
        for (int i = 0; i < phase2BombCount; i++)
        {
            float t = phase2BombCount == 1 ? 0.5f
                        : (float)i / (phase2BombCount - 1);
            float x = Mathf.Lerp(startX, endX, t);
            positions.Add(new Vector3(x, phase2DropY, 0f));
        }

        // Jatuhkan berurutan dengan jeda
        foreach (var pos in positions)
        {
            SpawnBomb(pos);
            yield return new WaitForSeconds(phase2Interval);
        }

        // Tunggu bom terakhir selesai meledak
        yield return new WaitForSeconds(warningDuration + 1f);
    }

    // Fase 3 — acak berurutan
    private IEnumerator Phase3Pattern()
    {
        // Generate posisi acak
        List<Vector3> positions = new List<Vector3>();

        for (int i = 0; i < phase3BombCount; i++)
        {
            float x = Random.Range(phase3MinX, phase3MaxX);
            float y = Random.Range(phase3MinY, phase3MaxY);
            positions.Add(new Vector3(x, y, 0f));
        }

        // Jatuhkan berurutan
        foreach (var pos in positions)
        {
            SpawnBomb(pos);
            yield return new WaitForSeconds(phase3Interval);
        }

        yield return new WaitForSeconds(warningDuration + 1f);
    }

    private void SpawnBomb(Vector3 targetPos)
    {
        if (bombPrefab == null) return;

        // Spawn di atas target
        Vector3 spawnPos = new Vector3(targetPos.x,
                           targetPos.y + 10f, 0f);

        GameObject bomb = Instantiate(bombPrefab,
                          spawnPos, Quaternion.identity);

        BossBomb bombScript = bomb.GetComponent<BossBomb>();
        if (bombScript != null)
            bombScript.Initialize(targetPos);
    }
}