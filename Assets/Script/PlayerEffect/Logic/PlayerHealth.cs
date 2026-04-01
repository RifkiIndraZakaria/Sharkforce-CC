using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using System.Collections;

// Tambahkan enum di atas class
public enum DeathCause
{
    Drowning,   // health habis karena drain
    EatenByEnemy,
    HitObstacle,
    CrushedByShip
}

public class PlayerHealth : MonoBehaviour
{
    private const float DefaultMaxHealth = 120f;

    [Header("Health")]
    [SerializeField] private float maxHealth = 120f;
    [SerializeField] private float currentHealth;
    [SerializeField] private float spawnProtectionDuration = 0.5f;
    [SerializeField] private bool debugDamageEvents = true;

    [Header("Drain seiring waktu")]
    [SerializeField] private float drainPerSecond = 2f;

    [Header("Pressure")]
    private WaterPressure waterPressure;

    [Header("Dash cost")]
    [SerializeField] private float dashHealthCost = 5f;

    [Header("Low health threshold")]
    [SerializeField] private float lowHealthPercent = 0.3f;

    [Header("Death References")]
    [SerializeField] private Light2D playerLight;   // drag Light 2D
    [SerializeField] private float deathGravity = .1f; // gravitasi saat mati
    [SerializeField] private GameObject explosionPrefab;

    [Header("Events")]
    public UnityEvent onDeath;
    public UnityEvent<float> onHealthChanged;
    public UnityEvent onLowHealth;
    public UnityEvent onHealthRecovered;


    private PlayerAnimator playerAnimator;
    private PlayerWaterTrail playerWaterTrail;
    private PlayerDash playerDash;
    private PlayerFollowMouse movement;
    private PlayerWaterPhysics waterPhysics;
    private PlayerReferenceBinder referenceBinder;
    private Rigidbody2D rb;
    private bool isLowHealth = false;
    private bool isDead = false;
    private bool isInvincible = false;
    private bool isNotifyingHealthChanged = false;
    private bool hasCompletedSpawnProtection = false;
    private float baseMaxHealth;
    public bool IsDead => isDead;
    private DeathCause lastDeathCause = DeathCause.Drowning;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f;
    public bool CanReceiveDamage => !isDead && !isInvincible;

    private void Awake()
    {
        EnsureValidHealthConfig();
        baseMaxHealth = maxHealth;
        playerAnimator = GetComponent<PlayerAnimator>();
        playerDash = GetComponent<PlayerDash>();
        playerWaterTrail = GetComponent<PlayerWaterTrail>();
        movement = GetComponent<PlayerFollowMouse>();
        waterPhysics = GetComponent<PlayerWaterPhysics>();
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        rb = GetComponent<Rigidbody2D>();
        waterPressure = GetComponent<WaterPressure>(); // auto-assigned, tidak perlu SerializeField
        ResolveReferences();
    }

    private void OnEnable()
    {
        EnsureValidHealthConfig();
        ResetHealthState();
    }

    private void OnValidate()
    {
        EnsureValidHealthConfig();
    }

    private void Start()
    {
        if (!hasCompletedSpawnProtection)
            StartCoroutine(SpawnProtectionRoutine());

        NotifyHealthChanged();
    }

    private void ResetHealthState()
    {
        EnsureValidHealthConfig();
        currentHealth = maxHealth;
        isDead = false;
        isLowHealth = false;
        hasCompletedSpawnProtection = false;
        isInvincible = spawnProtectionDuration > 0f;

        if (rb != null)
            rb.linearDamping = 0f;

        if (playerLight != null)
        {
            playerLight.enabled = true;
        }

        if (playerAnimator != null)
        {
            playerAnimator.enabled = true;
            playerAnimator.SetFearEyes(false);
        }

        NotifyHealthChanged();
    }

    private void Update()
    {
        if (isDead) return;

        DrainHealthOverTime();
        CheckLowHealth();
    }

    private void DrainHealthOverTime()
    {
        if (isInvincible) return;

        // Drain dikalikan pressure multiplier
        float multiplier = waterPressure != null
                           ? waterPressure.GetDrainMultiplier()
                           : 1f;

        TakeDamage(drainPerSecond * multiplier * Time.deltaTime);
    }

    private void CheckLowHealth()
    {
        if (!isLowHealth && HealthPercent <= lowHealthPercent)
        {
            isLowHealth = true;
            onLowHealth?.Invoke();
            playerAnimator?.SetFearEyes(true);
        }
        else if (isLowHealth && HealthPercent > lowHealthPercent)
        {
            isLowHealth = false;
            onHealthRecovered?.Invoke();
            playerAnimator?.SetFearEyes(false);
        }
    }

    // Update TakeDamage — tambahkan parameter opsional
    public void TakeDamage(float amount, DeathCause cause = DeathCause.Drowning)
    {
        if (!CanReceiveDamage)
        {
            LogDamageEvent("IGNORED_DAMAGE", amount, cause);
            return;
        }

        lastDeathCause = cause;
        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
        LogDamageEvent("TAKE_DAMAGE", amount, cause);
        NotifyHealthChanged();

        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        NotifyHealthChanged();
    }

    public void OnDash()
    {
        TakeDamage(dashHealthCost);
    }

    // Update Die — kirim penyebab ke GameSessionData
    private void Die()
    {
        // Tidak bisa mati kalau result sudah tampil
        if (ResultUI.Instance != null && ResultUI.Instance.IsShowing)
            return;

        isDead = true;

        string causeText = lastDeathCause switch
        {
            DeathCause.Drowning => "Tenggelam",
            DeathCause.EatenByEnemy => "Dimakan Musuh",
            DeathCause.HitObstacle => "Terkena Rintangan",
            DeathCause.CrushedByShip => "Tertabrak Kapal", // <-- TAMBAHAN BARU
            _ => "Tidak Diketahui"
        };

        // Ganti GameSessionData dengan GameManager
        GameManager.Instance?.EndSession(causeText);

        if (playerWaterTrail != null) playerWaterTrail.enabled = false;
        if (movement != null) movement.enabled = false;
        if (playerDash != null) playerDash.enabled = false;
        if (waterPhysics != null) waterPhysics.enabled = false;

        // ── BUG FIX "Terjun Bebas" ────────────────────────────────────────
        // Matikan SEMUA Collider2D pada player dan seluruh child-nya.
        // Tanpa ini, boss yang bergerak via transform.position akan terus
        // mendorong Rigidbody player lewat physics overlap resolution,
        // sehingga velocity yang sudah di-zero-kan langsung ter-override
        // lagi di frame berikutnya → player terpental/terjun bebas.
        foreach (var col in GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        rb.linearVelocity = Vector2.zero;
        // Tambah sedikit linear damping agar tidak melayang liar
        // jika ada residual force yang sempat masuk sebelum collider dimatikan.
        rb.linearDamping = 3f;
        rb.gravityScale = deathGravity;  // drift pelan ke bawah sebagai efek visual

        playerAnimator?.SetFearEyes(true);
        playerAnimator?.StopAnimator();
        if (playerAnimator != null) playerAnimator.enabled = false;

        if (playerLight != null)
            StartCoroutine(FadeOutLight());

        onDeath?.Invoke();
    }

    private void ResolveReferences()
    {
        if (referenceBinder == null)
            referenceBinder = GetComponent<PlayerReferenceBinder>();

        if (playerLight == null)
            playerLight = referenceBinder != null
                ? referenceBinder.PlayerLight
                : GetComponentInChildren<Light2D>(true);

        if (rb == null)
            rb = referenceBinder != null
                ? referenceBinder.PlayerRigidbody
                : GetComponent<Rigidbody2D>();
    }

    private IEnumerator FadeOutLight()
    {
        float duration = 1.5f;
        float elapsed = 0f;
        float startIntensity = playerLight.intensity;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            playerLight.intensity = Mathf.Lerp(startIntensity, 0f, elapsed / duration);
            yield return null;
        }

        playerAnimator?.SetFearEyes(true);
        playerLight.intensity = 0f;
        playerLight.enabled = false;
    }

    public void SetInvincible(bool invincible)
    {
        isInvincible = invincible;
        //Debug.Log($"Player invincible: {invincible}");
    }

    private IEnumerator SpawnProtectionRoutine()
    {
        if (spawnProtectionDuration > 0f)
            yield return new WaitForSeconds(spawnProtectionDuration);

        hasCompletedSpawnProtection = true;
        isInvincible = false;
    }

    public void ApplyDurabilityUpgrade(int upgradeLevel, float healthPerLevel)
    {
        EnsureValidHealthConfig();
        float previousMaxHealth = maxHealth;
        maxHealth = baseMaxHealth + Mathf.Max(0, upgradeLevel) * Mathf.Max(0f, healthPerLevel);
        maxHealth = Mathf.Max(1f, maxHealth);

        if (currentHealth <= 0f || Mathf.Approximately(previousMaxHealth, 0f))
        {
            currentHealth = maxHealth;
        }
        else
        {
            float healthPercent = Mathf.Clamp01(currentHealth / previousMaxHealth);
            currentHealth = Mathf.Clamp(maxHealth * healthPercent, 0f, maxHealth);
        }

        NotifyHealthChanged();
    }

    private void EnsureValidHealthConfig()
    {
        if (maxHealth <= 0f)
        {
            maxHealth = DefaultMaxHealth;
            Debug.LogWarning("[PlayerHealth] maxHealth <= 0 terdeteksi. Nilai dipulihkan ke default 120. Cek nilai prefab Player.", this);
        }

        if (baseMaxHealth <= 0f)
            baseMaxHealth = maxHealth;
    }

    // --- FUNGSI BARU UNTUK INSTA-KILL ---
    public void InstaKill()
    {
        if (!CanReceiveDamage)
        {
            LogDamageEvent("IGNORED_INSTA_KILL", currentHealth, DeathCause.CrushedByShip);
            return;
        }

        // 1. Munculkan partikel ledakan
        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            CameraShake.Instance?.Shake(0.5f, 0.5f); // Opsional: Beri getaran kamera keras
        }

        // 2. Sembunyikan SEMUA SpriteRenderer (root + children) agar
        //    tidak ada bagian tubuh yang masih terlihat setelah ledakan.
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            sr.enabled = false;

        // 3. Matikan SEMUA Collider2D (root + children) — penting agar
        //    Die() tidak menerima lagi dorongan fisika dari boss.
        //    Menggunakan GetComponentsInChildren agar child collider
        //    (misal hitbox terpisah) ikut dimatikan.
        foreach (var col in GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        // 4. Set HP jadi 0 dan panggil fungsi Die bawaanmu dengan penyebab spesifik
        currentHealth = 0f;
        lastDeathCause = DeathCause.CrushedByShip;
        LogDamageEvent("INSTA_KILL", MaxHealth, lastDeathCause);

        Die();
    }

    private void LogDamageEvent(string action, float amount, DeathCause cause)
    {
        if (!debugDamageEvents)
            return;

        Debug.Log(
            $"[PlayerHealth] {action} | amount={amount:F2} | cause={cause} | hp={currentHealth:F2}/{maxHealth:F2} | frame={Time.frameCount} | object={name}",
            this
        );
    }

    private void NotifyHealthChanged()
    {
        if (isNotifyingHealthChanged)
        {
            Debug.LogWarning("[PlayerHealth] Re-entrant onHealthChanged terdeteksi. Cek listener yang memanggil Heal/TakeDamage lagi.", this);
            return;
        }

        isNotifyingHealthChanged = true;
        try
        {
            onHealthChanged?.Invoke(HealthPercent);
        }
        finally
        {
            isNotifyingHealthChanged = false;
        }
    }



}
