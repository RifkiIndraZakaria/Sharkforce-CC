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
    [SerializeField] private GlassShield glassShield;

    [Header("Phase 3 Settings")]
    [SerializeField] private float pullRadius = 12f;
    [SerializeField] private float pullForce = 4f;
    [SerializeField] private float phase3ScaleMultiplier = 1.5f;

    [Header("Audio")]
    [SerializeField] private AudioClip sfxCharging;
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

    // --- TAMBAHAN BARU: AudioSource Mandiri Khusus ---
    private AudioSource dedicatedChargeAudio;

    private void Awake()
    {
        bossMovement = GetComponentInParent<BossMovement>();

        // Membuat AudioSource mandiri secara dinamis untuk Charging
        dedicatedChargeAudio = gameObject.AddComponent<AudioSource>();
        dedicatedChargeAudio.playOnAwake = false;
        dedicatedChargeAudio.loop = true;
        dedicatedChargeAudio.spatialBlend = 1f; // Suara 3D
        dedicatedChargeAudio.priority = 0; // PRIORITAS TERTINGGI (Mencegah hilang tertimpa musik)
    }

    private void Update()
    {
        if (dedicatedChargeAudio == null) return;

        // Jika game sedang di-pause (Time.timeScale == 0) dan audio masih jalan
        if (Time.timeScale == 0f && dedicatedChargeAudio.isPlaying)
        {
            dedicatedChargeAudio.Pause();
        }
        // Jika game kembali berjalan (Time.timeScale > 0), bos MASIH dalam mode charging, tapi audio berhenti
        else if (Time.timeScale > 0f && !dedicatedChargeAudio.isPlaying && isCharging)
        {
            dedicatedChargeAudio.UnPause();
        }
    }

    public IEnumerator ExecuteAttack(Transform player, int phase)
    {
        if (playerRb == null && player != null)
            playerRb = player.GetComponent<Rigidbody2D>();

        PlayerHealth playerHealth = null;
        if (player != null)
            playerHealth = player.GetComponent<PlayerHealth>();

        if (bossMovement != null)
            yield return StartCoroutine(bossMovement.MoveToCenterRoutine());

        activeWarning = WarningIndicatorManager.Instance?.ShowWarning(transform, new Color(1f, 0.8f, 0f));

        isCharging = true;
        bossCore.SetVulnerable(true, phase);
        PlayChargingSfx(); // Memanggil jalur audio yang baru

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
            if (dedicatedChargeAudio != null) dedicatedChargeAudio.Stop();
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
        SpriteRenderer ringSprite = ring.GetComponentInChildren<SpriteRenderer>();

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

            float scale = Mathf.Lerp(0f, finalMaxScale, t);
            ring.transform.localScale = Vector3.one * scale;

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

    private void PlayConfiguredSfx(AudioClip clip, Vector3? worldPosition = null, float? minDistanceOverride = null, float? maxDistanceOverride = null)
    {
        if (clip == null || SoundManager.Instance == null) return;

        if (!useDistanceBasedSfx)
        {
            SoundManager.Instance.PlaySFX(clip);
            return;
        }

        SoundManager.Instance.PlayWorldSFX(clip, worldPosition ?? transform.position, 1f, minDistanceOverride ?? releaseSfxMinDistance, maxDistanceOverride ?? releaseSfxMaxDistance);
    }

    // --- PERBAIKAN: Fungsi pemanggil audio baru ---
    private void PlayChargingSfx()
    {
        if (sfxCharging == null || dedicatedChargeAudio == null) return;

        dedicatedChargeAudio.clip = sfxCharging;
        dedicatedChargeAudio.minDistance = chargeSfxMinDistance;
        dedicatedChargeAudio.maxDistance = chargeSfxMaxDistance;

        // Mengikuti volume SFX global
        dedicatedChargeAudio.volume = SoundManager.Instance != null ? SoundManager.Instance.SFXVolume : 1f;

        dedicatedChargeAudio.Play();
    }

    private void EndChargeState()
    {
        isCharging = false;
        WarningIndicatorManager.Instance?.HideWarning(activeWarning);
        activeWarning = null;
        bossCore.SetVulnerable(false);
        glassShield?.SetShieldOpen(false);
        bossVisual?.ResetChargeVisual();

        // Mematikan suara charging khusus
        if (dedicatedChargeAudio != null) dedicatedChargeAudio.Stop();

        if (bossMovement != null)
            bossMovement.ResumePatrol();
    }
}