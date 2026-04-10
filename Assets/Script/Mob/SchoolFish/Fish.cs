using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Perilaku ikan individual dalam kawanan.
/// Menggabungkan logika Boids (Cohesion, Separation) dengan 
/// sistem visual animasi Normal/Flip.
/// </summary>
public class Fish : MonoBehaviour
{
    private enum FishState { Schooling, Scattering, Returning }

    // ── Referensi ─────────────────────────────────────────────
    private FishSchool school;
    private FishSchoolData data;

    [Header("Visuals & Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject normalRoot; // Masukkan child "Normal" ke sini
    [SerializeField] private GameObject flipRoot;   // Masukkan child "Flip" ke sini

    // ── State ─────────────────────────────────────────────────
    private FishState state = FishState.Schooling;
    private Vector2 logicalPosition; // posisi murni tanpa efek visual bobbing
    private Vector2 velocity;
    private Vector2 scatterDirection;
    private float bobTimer;
    private float flipTimeoutTimer;
    private const float MAX_FLIP_TIME = 0.3f;

    // Status animasi
    private bool isFacingRight = false; // Jika sprite asli menghadap KIRI, biarkan false
    private bool isFlipping = false;


    // ── Public ────────────────────────────────────────────────
    public Vector2 LogicalPosition => logicalPosition;

    private void Start()
    {
        // Pastikan visual awal diset dengan benar
        if (normalRoot != null) normalRoot.SetActive(true);
        if (flipRoot != null) flipRoot.SetActive(false);
    }

    public void Initialize(FishSchool school, FishSchoolData data)
    {
        this.school = school;
        this.data = data;
        logicalPosition = transform.position;

        // Randomize awal bobbing agar ikan tidak naik turun secara serempak
        bobTimer = Random.Range(0f, 10f);
    }

    private void Update()
    {
        if (school == null || data == null) return;

        CalculateVelocity();

        // Update posisi secara logika
        logicalPosition += velocity * Time.deltaTime;

        // Tambahkan efek bobbing (naik-turun sedikit di air)
        bobTimer += Time.deltaTime * 2f;
        float bobOffset = Mathf.Sin(bobTimer) * 0.05f;

        // Terapkan ke Transform sesungguhnya
        transform.position = logicalPosition + new Vector2(0f, bobOffset);

        // Update arah hadap dan animasi
        UpdateVisuals();
    }

    // ── Logika Kawanan (Boids) ────────────────────────────────
    private void CalculateVelocity()
    {
        switch (state)
        {
            case FishState.Schooling:
                // 1. Menuju pusat (Cohesion)
                Vector2 toCenter = school.SchoolCenter - logicalPosition;
                Vector2 cohesion = toCenter.normalized * data.followSpeed;

                // 2. Menjauhi teman (Separation)
                Vector2 separation = Vector2.zero;
                int separateCount = 0;

                foreach (Fish other in school.Fishes)
                {
                    if (other == this || other == null) continue;

                    float dist = Vector2.Distance(logicalPosition, other.LogicalPosition);
                    if (dist < data.separationRadius && dist > 0.001f)
                    {
                        Vector2 away = (logicalPosition - other.LogicalPosition).normalized;
                        separation += away / dist; // Semakin dekat, gaya menolak semakin kuat
                        separateCount++;
                    }
                }

                if (separateCount > 0)
                {
                    separation = (separation / separateCount).normalized * data.separationForce;
                }

                // Gabungkan gaya
                Vector2 targetVelocity = cohesion + separation;
                velocity = Vector2.Lerp(velocity, targetVelocity, Time.deltaTime * 2f);

                // Batasi kecepatan maksimal saat santai
                if (velocity.magnitude > data.wanderSpeed)
                    velocity = velocity.normalized * data.wanderSpeed;
                break;

            case FishState.Scattering:
                // Bergerak lurus cepat menjauh saat player mendekat
                velocity = scatterDirection * data.scatterSpeed;
                break;

            case FishState.Returning:
                // Kembali perlahan ke pusat kawanan
                Vector2 returnDir = (school.SchoolCenter - logicalPosition).normalized;
                velocity = Vector2.Lerp(velocity, returnDir * data.returnSpeed, Time.deltaTime * 3f);

                // Jika sudah cukup dekat dengan pusat, kembali ke mode normal (Schooling)
                if (Vector2.Distance(logicalPosition, school.SchoolCenter) < data.schoolRadius)
                {
                    state = FishState.Schooling;
                }
                break;
        }
    }

    // ── Logika Visual & Animasi (Flip) ────────────────────────
    private void UpdateVisuals()
    {
        // Jika sedang flipping, jalankan timer failsafe
        if (isFlipping)
        {
            flipTimeoutTimer -= Time.deltaTime;
            // Jika melebihi batas waktu tapi event tidak terpanggil, panggil paksa!
            if (flipTimeoutTimer <= 0f)
            {
                //Debug.LogWarning("[Fish] Failsafe aktif! Animation Event OnFlipFinished tidak terpanggil.");
                OnFlipFinished();
            }
            return; // Abaikan input arah baru selama proses flip berlangsung
        }

        // Cek arah gerak ikan berdasarkan velocity
        if (Mathf.Abs(velocity.x) > 0.1f)
        {
            bool movingRight = velocity.x > 0f;

            // Jika arah gerak BERBEDA dengan arah hadap saat ini, mulai putar!
            if (movingRight != isFacingRight)
            {
                StartFlip(movingRight);
            }
        }
    }

    private void StartFlip(bool movingRight)
    {
        isFlipping = true;
        isFacingRight = movingRight;
        flipTimeoutTimer = MAX_FLIP_TIME; // Reset timer failsafe

        // 1. Matikan visual normal, nyalakan visual flip
        if (normalRoot != null) normalRoot.SetActive(false);
        if (flipRoot != null) flipRoot.SetActive(true);

        // 2. Mainkan animasi
        if (animator != null)
        {
            animator.SetTrigger("Flip");
        }
        else
        {
            // Fallback instan
            OnFlipFinished();
        }
    }

    /// <summary>
    /// FUNGSI INI HARUS DIPANGGIL LEWAT ANIMATION EVENT
    /// Letakkan event ini di FRAME TERAKHIR pada Animation Clip "Flip"
    /// </summary>
    public void OnFlipFinished()
    {
        if (flipRoot != null) flipRoot.SetActive(false);
        if (normalRoot != null) normalRoot.SetActive(true);

        // UBAH BARIS INI: 
        // Jika sprite asli menghadap KANAN, maka saat bergerak ke KANAN scale = 1, saat ke KIRI scale = -1
        float scaleX = isFacingRight ? 1f : -1f;

        if (normalRoot != null)
        {
            normalRoot.transform.localScale = new Vector3(scaleX, 1f, 1f);
        }

        isFlipping = false;
    }

    // ── Public API (Dipanggil oleh FishSchool) ────────────────

    public void OnScatter(Vector2 threatPosition)
    {
        state = FishState.Scattering;

        // Arah dasar: menjauhi ancaman
        Vector2 awayDir = (logicalPosition - threatPosition).normalized;

        // Tambah variasi sudut agar menyebar seperti kipas
        float randomAngle = Random.Range(-data.scatterAngleVariation, data.scatterAngleVariation);
        scatterDirection = RotateVector(awayDir, randomAngle);
    }

    public void OnReturn()
    {
        state = FishState.Returning;
    }

    // ── Utility ───────────────────────────────────────────────

    private static Vector2 RotateVector(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }
}