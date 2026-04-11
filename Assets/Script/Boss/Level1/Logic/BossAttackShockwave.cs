using UnityEngine;
using System.Collections;

public class BossAttackShockwave : MonoBehaviour
{
    [SerializeField] private GameObject shockwaveRingPrefab;
    [SerializeField] private BossCore bossCore;
    [SerializeField] private BossVisual bossVisual;
    [SerializeField] private float chargeDuration = 1.5f;
    [SerializeField] private float expandSpeed = 5f;

    [Header("Glass Shield - Opsional")]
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

    [Header("Audio")]
    [Tooltip("Suara mendengung saat bos mengumpulkan energi")]
    [SerializeField] private AudioClip sfxCharging;
    [Tooltip("Suara ledakan/gelombang kejut saat ring dilepaskan")]
    [SerializeField] private AudioClip sfxShockwaveRelease;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float chargeSfxMinDistance = 2f;
    [SerializeField] private float chargeSfxMaxDistance = 18f;
    [SerializeField] private float releaseSfxMinDistance = 3f;
    [SerializeField] private float releaseSfxMaxDistance = 22f;

    private bool isCharging = false;
    private BossMovement bossMovement;
    private Rigidbody2D playerRb;
    private Coroutine visualCoroutine;
    private WarningIndicator activeWarning;

    private void Awake()
    {
        bossMovement = GetComponentInParent<BossMovement>();
    }

    public IEnumerator ExecuteAttack(Transform player, int phase)
    {
        if (playerRb == null && player != null)
            playerRb = player.GetComponent<Rigidbody2D>();

        PlayerHealth playerHealth = null;
        if (player != null)
            playerHealth = player.GetComponent<PlayerHealth>();

        if (phase == 3 && playerRb == null)
            Debug.LogWarning("playerRb null - pull tidak akan bekerja!");

        if (bossMovement != null)
            yield return StartCoroutine(bossMovement.MoveToCenterRoutine());

        activeWarning = WarningIndicatorManager.Instance?.ShowWarning(transform, new Color(1f, 0.8f, 0f));

        isCharging = true;
        bossCore.SetVulnerable(true, phase);
        PlayChargingSfx();

        glassShield?.SetShieldOpen(true);
        visualCoroutine = StartCoroutine(bossVisual.CoreCharging(chargeDuration));

        float elapsed = 0f;
        while (isCharging && elapsed < chargeDuration)
        {
            elapsed += Time.deltaTime;

            if (phase == 3 && player != null && playerRb != null)
            {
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

        if (isCharging)
        {
            SoundManager.Instance?.StopLoopingSFX(0.05f);
            yield return StartCoroutine(ReleaseShockwave(phase));
        }

        EndChargeState();
    }

    public void InterruptAttack()
    {
        isCharging = false;

        if (visualCoroutine != null)
        {
            StopCoroutine(visualCoroutine);
            visualCoroutine = null;
        }

        EndChargeState();
    }

    private IEnumerator ReleaseShockwave(int phase)
    {
        CameraShake.Instance?.Shake(0.5f, 0.4f);

        if (sfxShockwaveRelease != null)
            PlayConfiguredSfx(sfxShockwaveRelease, transform.position, releaseSfxMinDistance, releaseSfxMaxDistance);

        if (shockwaveRingPrefab == null) yield break;

        GameObject ring = Instantiate(shockwaveRingPrefab, transform.position, Quaternion.identity);

        // --- PERUBAHAN DI SINI ---
        // Gunakan GetComponentInChildren agar Unity mencari SpriteRenderer sampai ke dalam child-nya
        SpriteRenderer ringSprite = ring.GetComponentInChildren<SpriteRenderer>();
        // -------------------------

        Color startColor = Color.white;
        if (ringSprite != null) startColor = ringSprite.color;

        float elapsed = 0f;
        float baseMaxScale = 20f;
        float finalMaxScale = (phase == 3) ? baseMaxScale * phase3ScaleMultiplier : baseMaxScale;
        float duration = finalMaxScale / expandSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // 1. Perbesar Skala (Ini membesarkan objek parent 'ShockwaveRing', 
            // sehingga child 'Sprite' otomatis ikut membesar)
            float scale = Mathf.Lerp(0f, finalMaxScale, t);
            ring.transform.localScale = Vector3.one * scale;

            // 2. Fade Out Alpha pada child Sprite
            if (ringSprite != null)
            {
                Color fadeColor = startColor;
                fadeColor.a = Mathf.Lerp(startColor.a, 0f, t);
                ringSprite.color = fadeColor;
            }

            yield return null;
        }

        Destroy(ring);
    }

    private void PlayConfiguredSfx(
        AudioClip clip,
        Vector3? worldPosition = null,
        float? minDistanceOverride = null,
        float? maxDistanceOverride = null)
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
            minDistanceOverride ?? releaseSfxMinDistance,
            maxDistanceOverride ?? releaseSfxMaxDistance);
    }

    private void PlayChargingSfx()
    {
        Debug.Log($"PlayChargingSfx: clip={(sfxCharging != null ? sfxCharging.name : "null")}, sm={SoundManager.Instance != null}");

        if (sfxCharging == null || SoundManager.Instance == null)
            return;

        if (!useDistanceBasedSfx)
        {
            SoundManager.Instance.PlayLoopingSFX(sfxCharging);
            return;
        }

        SoundManager.Instance.PlayLoopingSFX(
            sfxCharging,
            transform,
            chargeSfxMinDistance,
            chargeSfxMaxDistance);
    }

    private void EndChargeState()
    {
        isCharging = false;
        WarningIndicatorManager.Instance?.HideWarning(activeWarning);
        activeWarning = null;
        bossCore.SetVulnerable(false);
        glassShield?.SetShieldOpen(false);
        bossVisual?.ResetChargeVisual();
        SoundManager.Instance?.StopLoopingSFX(0.1f);

        if (bossMovement != null)
            bossMovement.ResumePatrol();
    }

}
