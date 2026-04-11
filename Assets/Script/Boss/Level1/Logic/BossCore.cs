using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class BossCore : MonoBehaviour
{
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private bool isVulnerable = false;

    [Header("Glass Shield â€” Opsional")]
    [Tooltip("Drag GlassShield component ke sini. " +
             "Shield akan terbuka saat core vulnerable dan menutup kembali sesudahnya.")]
    [SerializeField] private GlassShield glassShield;

    // --- PENGATURAN BARU ---
    [Header("Core Hit Settings")]
    [Tooltip("Jeda waktu (detik) sebelum core bisa menerima damage dash lagi")]
    [SerializeField] private float hitCooldown = 0.5f;
    [Tooltip("Maksimal hit/damage yang bisa diterima core tiap fase charge")]
    [SerializeField] private int maxHitsPerCharge = 3;
    [Tooltip("Pengali damage dash player saat mengenai core.")]
    [SerializeField] private float dashDamageMultiplier = 2f;
    private float lastHitTime = 0f;

    [Header("Drone Controller")]
    [SerializeField] private BossAttackDrone attackDrone;

    [Header("Knockback Settings")]
    [SerializeField] private float knockbackForce = 15f; // Kekuatan pentalan
    [SerializeField] private float knockbackDuration = 0.3f; // Lama player kehilangan kontrol

    // --- AUDIO & VISUAL ---
    [Header("Audio")]
    [SerializeField] private AudioClip armorHitSound;
    [SerializeField] private AudioClip coreBrokenSound;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float armorHitMinDistance = 2f;
    [SerializeField] private float armorHitMaxDistance = 14f;
    [SerializeField] private float coreBrokenMinDistance = 3f;
    [SerializeField] private float coreBrokenMaxDistance = 20f;

    [Header("Visual Effects")]
    [SerializeField] private SpriteRenderer coreSprite;
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashDuration = 0.5f;

    [SerializeField] private GameObject arrowIndicator;

    public UnityEvent onCoreInterrupted;

    private int currentInterruptHits = 0;

    public void SetVulnerable(bool vulnerable, int phase = 1)
    {
        isVulnerable = vulnerable;

        if (arrowIndicator != null)
            arrowIndicator.SetActive(vulnerable);

        if (vulnerable)
        {
            // Reset hitungan dari nol setiap kali core mulai charge
            currentInterruptHits = 0;
        }

        // Buka / tutup GlassShield mengikuti status vulnerable
        glassShield?.SetShieldOpen(vulnerable);

        // Beri tahu drone untuk melindungi / berhenti melindungi core
        if (attackDrone != null)
            attackDrone.SetDronesEnraged(vulnerable);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Jangan proses apapun jika boss sudah mati
        if (bossHealth != null && bossHealth.IsDead) return;

        PlayerDash dash = other.GetComponent<PlayerDash>();

        // Pastikan yang menabrak adalah player yang sedang dash
        if (dash == null || !dash.IsDashing) return;

        // Jangan proses jika player sudah mati (mencegah knockback ke player mati)
        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph != null && ph.IsDead) return;

        // --- ATURAN 1: HANYA BISA DISERANG KETIKA CHARGE ---
        if (!isVulnerable)
        {
            // Mainkan suara pantulan ("Ting!")
            PlayConfiguredSfx(armorHitSound, transform.position, armorHitMinDistance, armorHitMaxDistance);

            // Berikan getaran kamera kecil
            CameraShake.Instance?.Shake(0.2f, 1f);

            // --- TERAPKAN KNOCKBACK ---
            PlayerKnockback knockback = other.GetComponent<PlayerKnockback>();
            if (knockback != null)
            {
                // Arah pantulan = Posisi Player dikurangi Posisi Core
                Vector2 bounceDir = (other.transform.position - transform.position).normalized;
                knockback.ApplyKnockback(bounceDir, knockbackForce, knockbackDuration);
            }

            // Hentikan eksekusi di sini agar tidak ada damage yang masuk
            return;
        }

        // --- ATURAN 2: TERDAPAT JEDA UNTUK MENERIMA DAMAGE ---
        if (Time.time - lastHitTime < hitCooldown)
        {
            // (Opsional) Jika ingin player terpental juga saat mukul terlalu cepat,
            // kamu bisa memanggil efek knockback di sini. Sementara kita return saja.
            return;
        }

        // --- ATURAN 3: TIAP CHARGE HANYA BISA MENERIMA MAKSIMAL DAMAGE ---
        if (currentInterruptHits >= maxHitsPerCharge) return;


        // --- EKSEKUSI DAMAGE ---

        // Catat waktu hit untuk cooldown berikutnya
        lastHitTime = Time.time;

        // Tambah hitungan masuk
        currentInterruptHits++;

        // Kurangi HP Boss
        bossHealth.TakeDamage(dash.DashDamage * dashDamageMultiplier);

        // Panggil efek Flash visual
        if (coreSprite != null)
        {
            StartCoroutine(FlashCoreRoutine());
        }

        // --- CEK APAKAH SUDAH MENCAPAI BATAS HIT ---
        if (currentInterruptHits >= maxHitsPerCharge)
        {
            // Segera matikan status vulnerable agar tidak bocor
            isVulnerable = false;
            if (arrowIndicator != null) arrowIndicator.SetActive(false);

            // Tutup kembali GlassShield saat core berhasil diinterupsi
            glassShield?.SetShieldOpen(false);

            // Panggil event untuk menyetop serangan Shockwave Boss
            onCoreInterrupted?.Invoke();

            // Efek suara & kamera saat core berhasil dihancurkan/diinterupsi
            PlayConfiguredSfx(coreBrokenSound, transform.position, coreBrokenMinDistance, coreBrokenMaxDistance);
            CameraShake.Instance?.Shake(0.5f, 0.3f);
        }
        else
        {
            // Efek suara & kamera jika hit masuk tapi belum mencapai max hit ("Ting!")
            PlayConfiguredSfx(armorHitSound, transform.position, armorHitMinDistance, armorHitMaxDistance);
            CameraShake.Instance?.Shake(0.2f, 0.1f);
        }
    }

    private IEnumerator FlashCoreRoutine()
    {
        if (coreSprite == null) yield break;

        Color originalColor = coreSprite.color;
        coreSprite.color = flashColor;

        yield return new WaitForSeconds(flashDuration);

        if (coreSprite != null)
        {
            coreSprite.color = originalColor;
        }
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
            minDistanceOverride ?? armorHitMinDistance,
            maxDistanceOverride ?? armorHitMaxDistance);
    }
}
