using UnityEngine;
using System.Collections;

public class BossAttackShockwave : MonoBehaviour
{
    [SerializeField] private GameObject shockwaveRingPrefab;
    [SerializeField] private BossCore bossCore;
    [SerializeField] private BossVisual bossVisual;
    [SerializeField] private float chargeDuration = 1.5f;
    [SerializeField] private float expandSpeed = 5f;

    [Header("Glass Shield — Opsional")]
    [Tooltip("Drag GlassShield ke sini. Shield terbuka saat charge dimulai " +
             "dan menutup saat charge selesai atau diinterupsi.")]
    [SerializeField] private GlassShield glassShield;

    [Header("Phase 3 Settings")]
    [Tooltip("Seberapa dekat player harus berada agar mulai tersedot")]
    [SerializeField] private float pullRadius = 12f;
    [Tooltip("Kekuatan tarikan. Jika lebih besar dari speed jalan player, player akan terseret mundur!")]
    [SerializeField] private float pullForce = 4f;
    [Tooltip("Berapa kali lipat besarnya ledakan di fase 3")]
    [SerializeField] private float phase3ScaleMultiplier = 1.5f;

    private bool isCharging = false;
    private BossMovement bossMovement;
    private Rigidbody2D playerRb;

    // 1. Tambahkan variabel untuk menyimpan coroutine visual
    private Coroutine visualCoroutine;

    private void Awake()
    {
        bossMovement = GetComponentInParent<BossMovement>();
    }

    public IEnumerator ExecuteAttack(Transform player, int phase)
    {
        if (playerRb == null && player != null)
            playerRb = player.GetComponent<Rigidbody2D>();

        // Ambil referensi PlayerHealth untuk mengecek status hidup/mati
        PlayerHealth playerHealth = null;
        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
        }

        if (phase == 3 && playerRb == null)
            Debug.LogWarning("playerRb null — pull tidak akan bekerja!");

        if (bossMovement != null)
            yield return StartCoroutine(bossMovement.MoveToCenterRoutine());

        WarningIndicator warning = WarningIndicatorManager.Instance?.ShowWarning(transform, new Color(1f, 0.8f, 0f));

        isCharging = true;
        bossCore.SetVulnerable(true, phase);

        // Buka shield saat core mulai charge — player bisa menyerang core
        glassShield?.SetShieldOpen(true);

        visualCoroutine = StartCoroutine(bossVisual.CoreCharging(chargeDuration));

        float elapsed = 0f;
        while (isCharging && elapsed < chargeDuration)
        {
            elapsed += Time.deltaTime;

            // Pastikan player ada, punya Rigidbody, DAN TIDAK MATI
            if (phase == 3 && player != null && playerRb != null)
            {
                // Jika player sudah mati, jangan tarik lagi
                if (playerHealth != null && playerHealth.IsDead)
                {
                    playerRb.linearVelocity = Vector2.zero;
                }
                else
                {
                    float dist = Vector3.Distance(transform.position, player.position);
                    if (dist < pullRadius)
                    {
                        Vector2 pullDir = ((Vector2)transform.position - (Vector2)player.position).normalized;
                        playerRb.AddForce(pullDir * pullForce, ForceMode2D.Force);
                    }
                }
            }

            yield return null;
        }

        WarningIndicatorManager.Instance?.HideWarning(warning);
        bossCore.SetVulnerable(false);

        // Tutup shield kembali setelah charge selesai (baik meledak maupun diinterupsi)
        glassShield?.SetShieldOpen(false);

        if (isCharging)
            yield return StartCoroutine(ReleaseShockwave(phase));

        isCharging = false;
        if (bossMovement != null) bossMovement.ResumePatrol();
    }

    public void InterruptAttack()
    {
        isCharging = false;

        // Hentikan coroutine visual secara paksa jika sedang berjalan
        if (visualCoroutine != null)
        {
            StopCoroutine(visualCoroutine);
            visualCoroutine = null;
        }

        // Pastikan shield SELALU tertutup saat serangan diinterupsi
        // (misalnya saat core berhasil dipukul atau saat phase transition)
        glassShield?.SetShieldOpen(false);

        // Pindahkan fungsi reset ke LUAR dari pengecekan if,
        // agar dipastikan SELALU tereksekusi (menghancurkan partikel dengan aman).
        if (bossVisual != null)
        {
            bossVisual.ResetChargeVisual();
        }
    }

    private IEnumerator ReleaseShockwave(int phase)
    {
        CameraShake.Instance?.Shake(0.5f, 0.4f);

        if (shockwaveRingPrefab == null) yield break;

        GameObject ring = Instantiate(shockwaveRingPrefab, transform.position, Quaternion.identity);

        float elapsed = 0f;
        float baseMaxScale = 20f;
        float finalMaxScale = (phase == 3) ? baseMaxScale * phase3ScaleMultiplier : baseMaxScale;
        float duration = finalMaxScale / expandSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float scale = Mathf.Lerp(0f, finalMaxScale, elapsed / duration);
            ring.transform.localScale = Vector3.one * scale;
            yield return null;
        }

        Destroy(ring);
    }
}
