using UnityEngine;
using System.Collections;

public class BossDrone : MonoBehaviour
{
    // ──────────────────────────────────────────
    // Inspector
    // ──────────────────────────────────────────

    [Header("Movement")]
    [Tooltip("Kecepatan drone mengejar player (unit/detik).")]
    [SerializeField] private float chaseSpeed = 3.5f;

    [Tooltip("Radius drone mulai mengejar player. Di luar radius ini drone melayang diam.")]
    [SerializeField] private float chaseRadius = 8f;

    [Tooltip("Jarak drone ke player untuk langsung meledak (proximity detonation).")]
    [SerializeField] private float proximityBlastRadius = 1.2f;

    [Tooltip("Waktu hidup drone sebelum otomatis meledak (detik).")]
    [SerializeField] private float lifetime = 6f;

    [Tooltip("Durasi animasi keluar dari boss sebelum mulai mengejar.")]
    [SerializeField] private float emergeDuration = 0.5f;

    //[Tooltip("Jarak drone bergerak menjauh dari boss saat emerge.")]
    //[SerializeField] private float emergeDistance = 1.5f;

    [Header("Damage")]
    [Tooltip("Damage saat meledak mengenai player.")]
    [SerializeField] private float explosionDamage = 20f;

    [Header("Crab Interaction")]
    [Tooltip("Radius sensor drone untuk mendeteksi kepiting di sekitarnya.")]
    [SerializeField] private float crabDetectionRadius = 5f;

    [Tooltip("Radius area damage ledakan.")]
    [SerializeField] private float explosionRadius = 2f;

    [Header("Visual & FX")]
    [SerializeField] private SpriteRenderer droneSprite;
    [SerializeField] private GameObject explosionEffectPrefab;
    [SerializeField] private GameObject trailEffectPrefab;     // partikel ekor saat terbang
    [SerializeField] private Color warningColor = new Color(1f, 0.3f, 0.1f);

    [Header("Eye Tracking Visual")]
    [Tooltip("Drag child GameObject 'Eye' ke sini")]
    [SerializeField] private Transform eyeTransform;
    [Tooltip("Batas maksimal mata bisa bergeser dari tengah (unit)")]
    [SerializeField] private float eyeTrackingRadius = 0.12f;
    [Tooltip("Seberapa cepat mata bergerak menatap target")]
    [SerializeField] private float eyeTrackingSpeed = 15f;

    [Tooltip("Drone berputar saat terbang (derajat/detik).")]
    [SerializeField] private float rotationSpeed = 180f;

    [Header("Warning — indikator di tepi layar")]
    [Tooltip("Aktifkan warning indicator arah drone di tepi layar.")]
    [SerializeField] private bool showWarningIndicator = true;

    [Header("Audio")]
    [SerializeField] private AudioClip sfxHum;          // suara dengung saat terbang
    [SerializeField] private AudioClip sfxExplode;      // suara meledak
    [SerializeField] private AudioClip sfxDestroyed;    // suara saat kena dash
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 18f;

    // ──────────────────────────────────────────
    // Private State
    // ──────────────────────────────────────────

    private Transform playerTransform;
    private PlayerHealth playerHealth;
    private bool isDead = false;
    private bool isEmerging = true;
    private float lifetimeTimer;
    private Rigidbody2D rb;
    private WarningIndicator warningIndicator;
    private GameObject activeTrail;
    private float originalChaseSpeed;
    private bool isEnraged = false;
    private Transform currentTarget;
    private Vector2 initialEyeLocalPos;

    // ──────────────────────────────────────────
    // Unity Lifecycle
    // ──────────────────────────────────────────

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (droneSprite == null)
            droneSprite = GetComponent<SpriteRenderer>();

        originalChaseSpeed = chaseSpeed;
    }

    private void Start()
    {
        lifetimeTimer = lifetime;

        if (eyeTransform != null)
        {
            initialEyeLocalPos = eyeTransform.localPosition;
        }

        // Cari player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }

        // Spawn trail
        if (trailEffectPrefab != null)
            activeTrail = Instantiate(trailEffectPrefab, transform.position,
                          Quaternion.identity, transform);

        // Warning indicator di tepi layar
        if (showWarningIndicator)
            warningIndicator = WarningIndicatorManager.Instance?
                .ShowWarning(transform, warningColor);

        StartCoroutine(DroneLifecycle());
    }

    private void Update()
    {
        if (isDead) return;
        if (isEmerging) return;

        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

        lifetimeTimer -= Time.deltaTime;
        if (lifetimeTimer <= 0f)
        {
            Explode();
            return;
        }

        // Cek jarak ledakan dengan target saat ini (bisa player, bisa kepiting)
        if (currentTarget != null)
        {
            // Jika target adalah player yang sudah mati, kosongkan target agar drone
            // tidak terus mengejar dan mencegah ledakan yang tidak perlu.
            PlayerHealth targetHealth = currentTarget.GetComponent<PlayerHealth>();
            if (targetHealth != null && targetHealth.IsDead)
            {
                currentTarget = null;
            }
            else
            {
                float dist = Vector2.Distance(transform.position, currentTarget.position);
                if (dist <= proximityBlastRadius)
                    Explode();
            }
        }

        UpdateEyeTracking();
    }

    // ──────────────────────────────────────────
    // Lifecycle Coroutine
    // ──────────────────────────────────────────

    private IEnumerator DroneLifecycle()
    {
        // ── FASE 1: Scatter (Menyebar dari boss) ────────────────────
        isEmerging = true;

        Vector3 startPos = transform.position;

        // Tentukan arah menyebar secara acak.
        // Y dibuat dominan ke atas/samping (-0.2f ke 1f) agar tidak langsung menabrak lantai arena
        Vector2 scatterDir = new Vector2(
            Random.Range(-1f, 1f),
            Random.Range(-0.2f, 1f)
        ).normalized;

        // Jarak lemparan dibuat acak agar formasi drone menyebar tidak beraturan
        float randomScatterDist = Random.Range(3f, 8f);
        Vector3 targetPos = startPos + (Vector3)(scatterDir * randomScatterDist);

        // Sedikit memperlama durasi keluar agar sebaran terlihat lebih jelas
        float scatterDuration = emergeDuration * 1.5f;
        float elapsed = 0f;

        while (elapsed < scatterDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / scatterDuration);

            // Ease out: Cepat di awal, melambat saat mencapai titik target
            float e = 1f - Mathf.Pow(1f - t, 3f);
            transform.position = Vector3.LerpUnclamped(startPos, targetPos, e);
            yield return null;
        }

        transform.position = targetPos;
        isEmerging = false;

        // Jeda dramatis sebelum drone mulai mengejar (opsional, sesuaikan feeling-nya)
        yield return new WaitForSeconds(0.3f);

        // ── FASE 2: Hunt (Mengejar target) ──────────────────────
        PlayConfiguredSfx(sfxHum);

        while (!isDead)
        {
            // Selalu update target setiap frame (Cek apakah ada kepiting yang mendekat)
            UpdateTarget();

            // Jika tidak ada target sama sekali (Player mati dan tidak ada kepiting)
            if (currentTarget == null)
            {
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, Time.deltaTime * 3f);
                yield return null;
                continue;
            }

            // Kejar target hanya jika berada di dalam chaseRadius.
            // Di luar radius, drone melayang diam — sesuai deskripsi field
            // "Di luar radius ini drone melayang diam".
            float distToTarget = Vector2.Distance(transform.position, currentTarget.position);
            if (distToTarget <= chaseRadius)
            {
                Vector2 dir = ((Vector2)currentTarget.position - (Vector2)transform.position).normalized;
                rb.linearVelocity = dir * chaseSpeed;
            }
            else
            {
                // Hover di tempat — perlahan kurangi kecepatan
                rb.linearVelocity = Vector2.Lerp(
                    rb.linearVelocity, Vector2.zero, Time.deltaTime * 2f);
            }

            yield return null;
        }
    }

    // ──────────────────────────────────────────
    // Collision — kena dash player
    // ──────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;

        BossDrone otherDrone = other.GetComponent<BossDrone>();
        if (otherDrone != null && otherDrone != this)
        {
            otherDrone.Explode();
            Explode();
            return;
        }

        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            // Kena dash → hancur tanpa melukai player
            DestroyedByDash();
            return;
        }

        // Menyentuh player tapi tidak sedang dash
        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph == null) return;

        // Jangan meledak pada player yang sudah mati — mencegah
        // efek ledakan dan damage yang tidak perlu setelah player
        // mati oleh sebab lain (misal ditabrak kapal atau kehabisan HP).
        if (ph.IsDead) return;

        Explode();
    }

    // ──────────────────────────────────────────
    // Death Methods
    // ──────────────────────────────────────────

    /// <summary>Drone kena dash — langsung mati, tidak melukai player.</summary>
    private void DestroyedByDash()
    {
        if (isDead) return;
        isDead = true;

        PlayConfiguredSfx(sfxDestroyed);
        CameraShake.Instance?.Shake(0.15f, 0.1f);

        CleanupWarning();

        // Efek mati kecil
        if (explosionEffectPrefab != null)
        {
            GameObject fx = Instantiate(explosionEffectPrefab,
                            transform.position, Quaternion.identity);
            // Skala kecil agar beda dengan ledakan normal
            fx.transform.localScale = Vector3.one * 0.4f;
        }

        Destroy(gameObject);
    }

    /// <summary>Drone meledak — area damage ke player.</summary>
    public void Explode()
    {
        if (isDead) return;
        isDead = true;

        PlayConfiguredSfx(sfxExplode);
        CameraShake.Instance?.Shake(0.3f, 0.2f);

        CleanupWarning();

        // Spawn efek ledakan
        if (explosionEffectPrefab != null)
            Instantiate(explosionEffectPrefab, transform.position,
                        Quaternion.identity);

        if (BossCinematic.Instance != null && BossCinematic.Instance.IsPlayingCinematic)
        {
            // Langsung hancurkan objek tanpa memberikan damage atau efek ledakan besar
            Destroy(gameObject);
            return;
        }

        // Area damage — cek semua collider dalam radius
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, explosionRadius);

        foreach (var hit in hits)
        {
            SeaweedWave rumput = hit.GetComponent<SeaweedWave>();
            if (rumput != null)
            {
                // Dorongannya sedikit lebih pelan dibanding bom besar
                float arah = (hit.transform.position.x > transform.position.x) ? 8f : -8f;
                rumput.HitByShockwave(arah);
                continue;
            }

            PlayerHealth ph = hit.GetComponent<PlayerHealth>();
            if (ph == null || ph.IsDead) continue;

            // I-Frame: tidak damage player yang sedang dash
            PlayerDash dash = hit.GetComponent<PlayerDash>();
            if (dash != null && dash.IsDashing) continue;

            ph.TakeDamage(explosionDamage, DeathCause.EatenByEnemy);

            // Knockback ke arah menjauhi ledakan
            PlayerKnockback knockback = hit.GetComponent<PlayerKnockback>();
            if (knockback != null)
            {
                Vector2 dir = ((Vector2)hit.transform.position
                              - (Vector2)transform.position).normalized;
                knockback.ApplyKnockback(dir, 6f, 0.3f);
            }
        }

        Destroy(gameObject);
    }

    // ──────────────────────────────────────────
    // Helpers
    // ──────────────────────────────────────────

    private bool IsPlayerDead()
        => playerHealth != null && playerHealth.IsDead;

    private void CleanupWarning()
    {
        if (warningIndicator != null)
        {
            WarningIndicatorManager.Instance?.HideWarning(warningIndicator);
            warningIndicator = null;
        }

        if (activeTrail != null)
        {
            activeTrail.transform.SetParent(null);
            Destroy(activeTrail, 1f);
        }
    }

    // Tambahkan fungsi baru ini di bagian bawah script
    public void SetEnrage(bool enraged)
    {
        isEnraged = enraged;
        if (enraged)
        {
            // Mode marah: Kecepatan 2x lipat dan warna jadi merah bata
            chaseSpeed = originalChaseSpeed * 1.5f;
            if (droneSprite != null) droneSprite.color = new Color(1f, 0.3f, 0.3f);
        }
        else
        {
            // Kembali normal
            chaseSpeed = originalChaseSpeed;
            if (droneSprite != null) droneSprite.color = Color.white;
        }
    }

    private void UpdateTarget()
    {
        // 1. Set target bawaan ke Player (jika player masih hidup)
        currentTarget = (playerTransform != null && !IsPlayerDead()) ? playerTransform : null;

        // 2. Pindai area sekitar untuk mencari kepiting
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, crabDetectionRadius);

        float closestDistance = Mathf.Infinity;
        Transform closestCrab = null;

        // 3. Cari kepiting yang paling dekat dengan drone
        foreach (var hit in hits)
        {
            CrabEnemy crab = hit.GetComponent<CrabEnemy>();
            if (crab != null)
            {
                float distanceToCrab = Vector2.Distance(transform.position, crab.transform.position);
                if (distanceToCrab < closestDistance)
                {
                    closestDistance = distanceToCrab;
                    closestCrab = crab.transform;
                }
            }
        }

        // 4. Jika ada kepiting di dekatnya, ganti target dari Player ke Kepiting terdekat!
        if (closestCrab != null)
        {
            currentTarget = closestCrab;
        }
    }

    // ── LOGIKA PERGERAKAN MATA YANG DIPERBARUI ────────────────
    private void UpdateEyeTracking()
    {
        // Jika belum masukin referensi Eye di inspector, abaikan
        if (eyeTransform == null) return;

        // Default: Mata kembali ke posisi awal lokal jika tidak ada target
        Vector2 targetEyePos = initialEyeLocalPos;

        if (currentTarget != null)
        {
            // 1. Cari arah dari drone menuju target (Ini masih World Space / Global)
            Vector2 worldDirection = (currentTarget.position - transform.position).normalized;

            // 2. PERBAIKAN: Konversi arah Global menjadi arah Lokal si Drone
            // Ini memastikan mata tetap bergeser ke arah player yang benar meski drone jungkir balik
            Vector2 localDirection = transform.InverseTransformDirection(worldDirection);

            // 3. Tentukan posisi tujuan mata menggunakan arah Lokal
            targetEyePos = initialEyeLocalPos + (localDirection * eyeTrackingRadius);
        }

        // 4. Gerakkan mata dengan mulus menggunakan Lerp
        eyeTransform.localPosition = Vector2.Lerp(
            eyeTransform.localPosition,
            targetEyePos,
            Time.deltaTime * eyeTrackingSpeed
        );

        // 5. PERBAIKAN: Kunci rotasi mata agar tidak ikut berputar
        // Quaternion.identity memaksa rotasi global mata selalu 0 (tegak)
        eyeTransform.rotation = Quaternion.identity;
    }
    // ──────────────────────────────────────────────────────────

    private void OnDrawGizmosSelected()
    {
        // Chase radius — kuning
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, chaseRadius);

        // Proximity blast — merah
        Gizmos.color = new Color(1f, 0.2f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, proximityBlastRadius);

        // Explosion radius — orange
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);

        Gizmos.color = new Color(0f, 1f, 1f, 0.3f); // Warna Cyan transparan
        Gizmos.DrawWireSphere(transform.position, crabDetectionRadius);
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
