using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BossAttackBomb : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject bombPrefab;

    // ──────────────────────────────────────────
    // FASE 2 — Pola Mengapit
    // ──────────────────────────────────────────
    [Header("Fase 2 — Mengapit Player")]
    [Tooltip("Berapa bom yang jatuh mengapit. Min 2.")]
    [SerializeField] private int phase2BombCount = 3;

    [Tooltip("Jarak horizontal bom pengapit dari posisi player (unit).")]
    [SerializeField] private float phase2FlankOffset = 2.5f;

    [Tooltip("Kedalaman Y tempat bom-bom fase 2 mendarat.")]
    [SerializeField] private float phase2DropY = -2f;

    [Tooltip("Jeda antar bom dijatuhkan (detik).")]
    [SerializeField] private float phase2Interval = 0.35f;

    [Tooltip("Bom pertama langsung di posisi player?")]
    [SerializeField] private bool phase2FirstBombOnPlayer = true;

    // ──────────────────────────────────────────
    // FASE 3 — Prediksi + Lingkaran Menyempit
    // ──────────────────────────────────────────
    [Header("Fase 3 — Prediksi + Kepungan")]
    [Tooltip("Berapa bom total di fase 3.")]
    [SerializeField] private int phase3BombCount = 5;

    [Tooltip("Radius lingkaran kepungan (unit).")]
    [SerializeField] private float phase3SurroundRadius = 3f;

    [Tooltip("Jeda antar bom dijatuhkan (detik).")]
    [SerializeField] private float phase3Interval = 0.25f;

    [Tooltip("Bom pertama langsung di prediksi posisi player?")]
    [SerializeField] private bool phase3FirstBombPredicted = true;

    [Tooltip("Seberapa jauh ke depan posisi player diprediksi (detik).")]
    [SerializeField] private float phase3PredictTime = 0.4f;

    [Tooltip("Batas atas Y agar bom tidak spawn di luar layar.")]
    [SerializeField] private float phase3MaxY = -0.5f;

    [Tooltip("Batas bawah Y.")]
    [SerializeField] private float phase3MinY = -6f;

    // ──────────────────────────────────────────
    // Shared
    // ──────────────────────────────────────────
    [Header("Shared")]
    [Tooltip("Durasi warning bom (harus sama dengan nilai di BossBomb.warningDuration).")]
    [SerializeField] private float warningDuration = 1.2f;

    [Tooltip("Batas kiri arena agar bom tidak keluar layar.")]
    [SerializeField] private float arenaMinX = -8f;

    [Tooltip("Batas kanan arena.")]
    [SerializeField] private float arenaMaxX = 8f;

    // ──────────────────────────────────────────
    // Private
    // ──────────────────────────────────────────
    private Transform playerTransform;
    private Rigidbody2D playerRb; // untuk membaca velocity (prediksi)

    // ──────────────────────────────────────────
    // Public API
    // ──────────────────────────────────────────

    public void SetPlayer(Transform player)
    {
        playerTransform = player;
        if (player != null)
            playerRb = player.GetComponent<Rigidbody2D>();
    }

    public IEnumerator ExecuteAttack(int phase)
    {
        if (phase == 2)
            yield return StartCoroutine(Phase2Pattern());
        else if (phase >= 3)
            yield return StartCoroutine(Phase3Pattern());
    }

    // ──────────────────────────────────────────
    // Fase 2 — Mengapit
    // ──────────────────────────────────────────

    private IEnumerator Phase2Pattern()
    {
        List<Vector3> positions = BuildFlankPositions();

        foreach (var pos in positions)
        {
            SpawnBomb(pos);
            yield return new WaitForSeconds(phase2Interval);
        }

        // Tunggu bom paling akhir selesai meledak
        yield return new WaitForSeconds(warningDuration + 0.8f);
    }

    /// <summary>
    /// Membangun posisi mengapit:
    ///   • Jika phase2FirstBombOnPlayer = true → bom pertama tepat di player,
    ///     bom berikutnya di kiri dan kanan dengan offset.
    ///   • Jika false → semua bom simetris kiri/kanan player.
    /// </summary>
    private List<Vector3> BuildFlankPositions()
    {
        List<Vector3> list = new List<Vector3>();

        float playerX = playerTransform != null
            ? playerTransform.position.x
            : 0f;

        if (phase2FirstBombOnPlayer)
        {
            // Bom 0 → posisi player
            list.Add(ClampedPos(playerX, phase2DropY));

            // Bom 1, 2, ... → kiri dan kanan bergantian
            for (int i = 1; i < phase2BombCount; i++)
            {
                float side = (i % 2 == 1) ? 1f : -1f;
                float multiplier = Mathf.Ceil(i / 2f);
                float x = playerX + side * phase2FlankOffset * multiplier;
                list.Add(ClampedPos(x, phase2DropY));
            }
        }
        else
        {
            // Semua simetris
            int half = phase2BombCount / 2;
            for (int i = -half; i <= half; i++)
            {
                if (phase2BombCount % 2 == 0 && i == 0) continue;
                float x = playerX + i * phase2FlankOffset;
                list.Add(ClampedPos(x, phase2DropY));
            }
        }

        return list;
    }

    // ──────────────────────────────────────────
    // Fase 3 — Prediksi + Kepungan
    // ──────────────────────────────────────────

    private IEnumerator Phase3Pattern()
    {
        List<Vector3> positions = BuildSurroundPositions();

        foreach (var pos in positions)
        {
            SpawnBomb(pos);
            yield return new WaitForSeconds(phase3Interval);
        }

        yield return new WaitForSeconds(warningDuration + 0.8f);
    }

    /// <summary>
    /// Membangun posisi kepungan:
    ///   • Bom pertama (opsional) → prediksi posisi player
    ///     berdasarkan velocity saat ini × phase3PredictTime.
    ///   • Bom berikutnya → melingkar di sekitar titik prediksi
    ///     dengan jarak phase3SurroundRadius, sudut dibagi rata.
    /// </summary>
    private List<Vector3> BuildSurroundPositions()
    {
        List<Vector3> list = new List<Vector3>();

        // Hitung posisi prediksi
        Vector2 predictedPos = GetPredictedPlayerPos();

        if (phase3FirstBombPredicted)
        {
            list.Add(ClampedPos(predictedPos.x, predictedPos.y));
        }

        // Jumlah bom lingkaran = total - (1 jika pakai prediksi)
        int surroundCount = phase3FirstBombPredicted
            ? phase3BombCount - 1
            : phase3BombCount;

        surroundCount = Mathf.Max(surroundCount, 1);

        // Mulai dari sudut acak agar tidak selalu sama
        float startAngle = Random.Range(0f, 360f);
        float angleStep = 360f / surroundCount;

        for (int i = 0; i < surroundCount; i++)
        {
            float angleDeg = startAngle + i * angleStep;
            float angleRad = angleDeg * Mathf.Deg2Rad;

            float x = predictedPos.x + Mathf.Cos(angleRad) * phase3SurroundRadius;
            float y = predictedPos.y + Mathf.Sin(angleRad) * phase3SurroundRadius;

            list.Add(ClampedPos(x, Mathf.Clamp(y, phase3MinY, phase3MaxY)));
        }

        return list;
    }

    private Vector2 GetPredictedPlayerPos()
    {
        if (playerTransform == null)
            return Vector2.zero;

        Vector2 currentPos = playerTransform.position;

        // Gunakan velocity Rigidbody jika tersedia
        if (playerRb != null)
        {
            Vector2 velocity = playerRb.linearVelocity;
            return currentPos + velocity * phase3PredictTime;
        }

        return currentPos;
    }

    // ──────────────────────────────────────────
    // Helper
    // ──────────────────────────────────────────

    /// <summary>Clamp posisi X agar tidak keluar arena.</summary>
    private Vector3 ClampedPos(float x, float y)
    {
        return new Vector3(Mathf.Clamp(x, arenaMinX, arenaMaxX), y, 0f);
    }

    private void SpawnBomb(Vector3 targetPos)
    {
        if (bombPrefab == null)
        {
            Debug.LogError("BossAttackBombSmart: bombPrefab belum di-assign!");
            return;
        }

        GameObject bomb = Instantiate(bombPrefab, targetPos, Quaternion.identity);
        BossBomb bombScript = bomb.GetComponent<BossBomb>();
        if (bombScript != null)
            bombScript.Initialize(targetPos);
    }

    // Gizmos — tampilkan arena batas
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        Gizmos.DrawLine(new Vector3(arenaMinX, phase2DropY, 0f),
                        new Vector3(arenaMaxX, phase2DropY, 0f));

        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(Vector3.zero, phase3SurroundRadius);
    }
}