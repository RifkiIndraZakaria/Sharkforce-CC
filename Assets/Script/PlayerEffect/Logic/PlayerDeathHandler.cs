using UnityEngine;
using UnityEngine.Events;
using System.Collections;

/// <summary>
/// Menangani seluruh urutan visual dan UI setelah player mati.
///
/// Memisahkan tanggung jawab post-death dari <see cref="PlayerHealth"/>
/// agar PlayerHealth fokus pada data (HP, drain, damage) saja, sedangkan
/// PlayerDeathHandler fokus pada:
///   • Efek kamera (shake, slow motion)
///   • Suara kematian
///   • Koordinasi tampilan GameOverUI dengan delay
///   • Event yang bisa di-subscribe oleh sistem lain
///
/// Setup di Inspector:
///   1. Pasang script ini pada GameObject Player yang sama dengan PlayerHealth.
///   2. Drag referensi yang dibutuhkan.
///   3. PlayerDeathHandler akan otomatis subscribe ke PlayerHealth.onDeath saat Awake.
/// </summary>
[RequireComponent(typeof(PlayerHealth))]
public class PlayerDeathHandler : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────
    // Inspector Fields
    // ─────────────────────────────────────────────────────────

    [Header("Referensi")]
    [Tooltip("Jika dikosongkan akan dicari otomatis via FindAnyObjectByType.")]
    [SerializeField] private GameOverUI gameOverUI;

    [Header("Delay Sebelum Game Over")]
    [Tooltip("Berapa detik setelah mati sebelum layar Game Over muncul.")]
    [SerializeField] private float gameOverDelay = 1.8f;

    [Header("Efek Kamera")]
    [SerializeField] private float deathShakeDuration  = 0.6f;
    [SerializeField] private float deathShakeMagnitude = 0.4f;

    [Header("Slow Motion saat Mati")]
    [SerializeField] private bool  useSlowMotion        = true;
    [Tooltip("Time.timeScale saat slow motion aktif (0.1 = sangat lambat).")]
    [SerializeField] private float slowMotionScale      = 0.25f;
    [Tooltip("Durasi efek slow motion (waktu nyata, bukan game time).")]
    [SerializeField] private float slowMotionDuration   = 0.6f;

    [Header("Suara Kematian")]
    [SerializeField] private AudioClip deathSound;

    [Header("Events")]
    [Tooltip("Dipanggil tepat setelah efek kematian selesai dan sebelum GameOverUI ditampilkan.")]
    public UnityEvent onDeathSequenceComplete;

    // ─────────────────────────────────────────────────────────
    // Private State
    // ─────────────────────────────────────────────────────────

    private PlayerHealth playerHealth;
    private bool hasTriggered = false;
    private Coroutine deathCoroutine;

    // ─────────────────────────────────────────────────────────
    // Unity Lifecycle
    // ─────────────────────────────────────────────────────────

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();

        if (playerHealth != null)
            playerHealth.onDeath.AddListener(OnPlayerDied);
        else
            Debug.LogError("[PlayerDeathHandler] PlayerHealth tidak ditemukan!", this);
    }

    private void Start()
    {
        // Fallback — cari GameOverUI jika belum di-assign di Inspector
        if (gameOverUI == null)
            gameOverUI = FindAnyObjectByType<GameOverUI>();
    }

    private void OnDestroy()
    {
        // Lepas listener agar tidak memory leak / error saat scene berpindah
        if (playerHealth != null)
            playerHealth.onDeath.RemoveListener(OnPlayerDied);

        // Kembalikan timeScale jika scene di-destroy saat slow motion aktif
        Time.timeScale = 1f;
    }

    // ─────────────────────────────────────────────────────────
    // Death Sequence
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Entry point — dipanggil oleh PlayerHealth.onDeath event.
    /// Aman dipanggil berkali-kali (guard hasTriggered mencegah double-trigger).
    /// </summary>
    private void OnPlayerDied()
    {
        if (hasTriggered) return;
        hasTriggered = true;

        if (deathCoroutine != null)
            StopCoroutine(deathCoroutine);

        deathCoroutine = StartCoroutine(DeathSequence());
    }

    /// <summary>
    /// Urutan lengkap efek kematian:
    ///   1. Suara kematian
    ///   2. Camera shake
    ///   3. Slow motion (opsional)
    ///   4. Kembalikan ke waktu normal
    ///   5. Tembak event onDeathSequenceComplete
    ///   6. Tunggu sisa delay lalu tampilkan GameOverUI
    /// </summary>
    private IEnumerator DeathSequence()
    {
        // 1. Efek audio
        if (deathSound != null)
            SoundManager.Instance?.PlaySFX(deathSound);

        // 2. Camera shake — gunakan unscaled agar terasa walau slow motion
        CameraShake.Instance?.Shake(deathShakeDuration, deathShakeMagnitude);

        // 3. Slow motion
        if (useSlowMotion)
            yield return StartCoroutine(SlowMotionRoutine());
        else
            yield return new WaitForSecondsRealtime(0.1f); // satu beat kecil

        // 4. Pastikan timeScale sudah kembali normal
        Time.timeScale = 1f;

        // 5. Beri tahu sistem lain bahwa efek kematian selesai
        onDeathSequenceComplete?.Invoke();

        // 6. Hitung sisa delay (dikurangi waktu yang sudah terpakai slow motion)
        float remainingDelay = Mathf.Max(0f, gameOverDelay - slowMotionDuration);
        yield return new WaitForSecondsRealtime(remainingDelay);

        // 7. Tampilkan Game Over UI
        ShowGameOver();
    }

    // ─────────────────────────────────────────────────────────
    // Slow Motion
    // ─────────────────────────────────────────────────────────

    private IEnumerator SlowMotionRoutine()
    {
        // ── Masuk slow motion ────────────────────────────────
        const float enterDuration = 0.05f;
        float elapsed = 0f;
        float startScale = Time.timeScale;

        while (elapsed < enterDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(startScale, slowMotionScale,
                             elapsed / enterDuration);
            yield return null;
        }
        Time.timeScale = slowMotionScale;

        // ── Tahan slow motion ────────────────────────────────
        yield return new WaitForSecondsRealtime(slowMotionDuration);

        // ── Keluar slow motion ───────────────────────────────
        const float exitDuration = 0.15f;
        elapsed = 0f;
        float currentScale = Time.timeScale;

        while (elapsed < exitDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(currentScale, 1f,
                             elapsed / exitDuration);
            yield return null;
        }
        Time.timeScale = 1f;
    }

    // ─────────────────────────────────────────────────────────
    // Game Over
    // ─────────────────────────────────────────────────────────

    private void ShowGameOver()
    {
        // Guard: jangan tampilkan Game Over jika Result sudah muncul
        // (misal player menyelesaikan tutorial tepat saat nyawa habis)
        if (ResultUI.Instance != null && ResultUI.Instance.IsShowing)
        {
            Debug.Log("[PlayerDeathHandler] ResultUI sudah tampil," +
                      " Game Over dilewati.");
            return;
        }

        if (gameOverUI != null)
        {
            gameOverUI.ShowGameOver();
        }
        else
        {
            Debug.LogWarning("[PlayerDeathHandler] GameOverUI tidak ditemukan! " +
                             "Pastikan ada GameOverUI di scene dan di-assign di Inspector.", this);
        }
    }

    // ─────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────

    /// <summary>
    /// Reset handler agar bisa digunakan kembali (misal saat retry level
    /// tanpa reload scene penuh).
    /// </summary>
    public void ResetHandler()
    {
        hasTriggered = false;
        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
            deathCoroutine = null;
        }
        Time.timeScale = 1f;
    }
}
