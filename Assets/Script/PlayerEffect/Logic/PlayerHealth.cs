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
    [Header("Health")]
    [SerializeField] private float maxHealth = 120f;
    [SerializeField] private float currentHealth;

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
    private Rigidbody2D rb;
    private bool isLowHealth = false;
    private bool isDead = false;
    private bool isInvincible = false;
    public bool IsDead => isDead;
    private DeathCause lastDeathCause = DeathCause.Drowning;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float HealthPercent => currentHealth / maxHealth;

    private void Awake()
    {
        playerAnimator = GetComponent<PlayerAnimator>();
        playerDash = GetComponent<PlayerDash>();
        playerWaterTrail = GetComponent<PlayerWaterTrail>();
        movement = GetComponent<PlayerFollowMouse>();
        waterPhysics = GetComponent<PlayerWaterPhysics>();
        rb = GetComponent<Rigidbody2D>();
        waterPressure = GetComponent<WaterPressure>(); // auto-assigned, tidak perlu SerializeField
    }

    private void Start()
    {
        currentHealth = maxHealth;
        onHealthChanged?.Invoke(HealthPercent);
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
        if (isDead) return;
        if (isInvincible) return; // ← tambahkan ini

        lastDeathCause = cause;
        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
        onHealthChanged?.Invoke(HealthPercent);

        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        onHealthChanged?.Invoke(HealthPercent);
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

        playerWaterTrail.enabled = false;
        movement.enabled = false;
        playerDash.enabled = false;
        waterPhysics.enabled = false;
        rb.gravityScale = deathGravity;
        rb.linearVelocity = Vector2.zero;

        playerAnimator?.SetFearEyes(true);
        playerAnimator?.StopAnimator();
        if (playerAnimator != null) playerAnimator.enabled = false;

        if (playerLight != null)
            StartCoroutine(FadeOutLight());

        onDeath?.Invoke();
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

    // --- FUNGSI BARU UNTUK INSTA-KILL ---
    public void InstaKill()
    {
        if (isDead) return;

        // 1. Munculkan partikel ledakan
        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            CameraShake.Instance?.Shake(0.5f, 0.5f); // Opsional: Beri getaran kamera keras
        }

        // 2. Sembunyikan visual player agar terlihat hancur lebur
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;

        // 3. Matikan collider agar tidak memicu trigger lain saat sedang proses mati
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // 4. Set HP jadi 0 dan panggil fungsi Die bawaanmu dengan penyebab spesifik
        currentHealth = 0f;
        lastDeathCause = DeathCause.CrushedByShip;

        Die();
    }



}
