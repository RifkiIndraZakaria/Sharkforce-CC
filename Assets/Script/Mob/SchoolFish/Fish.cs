using UnityEngine;

/// <summary>
/// Perilaku ikan individual dalam kawanan.
///
/// ┌─ STATE MACHINE ──────────────────────────────────────┐
/// │  Schooling  → Cohesion + Separation + Wander noise  │
/// │  Scattering → Kabur dari ancaman                    │
/// │  Returning  → Kembali ke pusat kawanan              │
/// └──────────────────────────────────────────────────────┘
///
/// Tidak menggunakan Rigidbody2D — posisi diatur manual
/// lewat transform untuk performa dan kontrol lebih baik.
/// </summary>
public class Fish : MonoBehaviour
{
    private enum FishState { Schooling, Scattering, Returning }

    // ── Referensi ─────────────────────────────────────────────
    private FishSchool school;
    private FishSchoolData data;
    private SpriteRenderer spriteRenderer;

    // ── State ─────────────────────────────────────────────────
    private FishState state = FishState.Schooling;
    private Vector2 logicalPosition; // posisi murni tanpa efek visual
    private Vector2 velocity;
    private Vector2 scatterDirection;
    private float bobTimer;

    // ── Public ────────────────────────────────────────────────
    // Dibaca ikan lain untuk perhitungan separation
    public Vector2 LogicalPosition => logicalPosition;

    // ─────────────────────────────────────────────────────────

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(FishSchool school, FishSchoolData data)
    {
        this.school = school;
        this.data = data;
        logicalPosition = transform.position;

        // Offset acak agar tiap ikan berbeda fase naik-turunnya
        // Kalau semua mulai dari 0, mereka semua gerak serentak = terlihat aneh
        bobTimer = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (school == null || data == null) return;

        bobTimer += Time.deltaTime * data.swimBobFrequency;

        // Update kecepatan berdasarkan state
        switch (state)
        {
            case FishState.Schooling: UpdateSchooling(); break;
            case FishState.Scattering: UpdateScattering(); break;
            case FishState.Returning: UpdateReturning(); break;
        }

        // Gerakkan posisi logis
        logicalPosition += velocity * Time.deltaTime;

        // Terapkan posisi ke transform + efek bob
        // KONSEP: logicalPosition = posisi "beneran"
        //         bobY = lapisan visual naik-turun di atas posisi beneran
        float bobY = Mathf.Sin(bobTimer) * data.swimBobAmplitude;
        transform.position = new Vector3(logicalPosition.x,
                                         logicalPosition.y + bobY,
                                         transform.position.z);
        UpdateFacingDirection();
    }

    // ── State: Schooling ──────────────────────────────────────

    private void UpdateSchooling()
    {
        // ──────────────────────────────────────────────────────
        // ATURAN 1: COHESION — Tarik ke pusat kawanan
        // Ini yang membuat kawanan tetap bersatu.
        // ──────────────────────────────────────────────────────
        Vector2 toCenter = school.SchoolCenter - logicalPosition;
        float distToCenter = toCenter.magnitude;
        Vector2 cohesionForce = distToCenter > 0.05f
            ? toCenter.normalized * data.followSpeed
            : Vector2.zero;

        // ──────────────────────────────────────────────────────
        // ATURAN 2: SEPARATION — Hindari ikan yang terlalu dekat
        // Ini yang membuat ikan tidak semua menumpuk di satu titik.
        // ──────────────────────────────────────────────────────
        Vector2 separationForce = CalculateSeparation();

        // ──────────────────────────────────────────────────────
        // ATURAN 3: WANDER NOISE — Gerakan acak kecil
        // Membuat kawanan terlihat "hidup" dan tidak robotik.
        // ──────────────────────────────────────────────────────
        Vector2 wanderNoise = Random.insideUnitCircle * 0.15f;

        // Gabungkan semua gaya
        Vector2 targetVelocity = cohesionForce
                               + (separationForce * data.separationForce)
                               + wanderNoise;

        // Lerp = akselerasi halus menuju target velocity
        // Tanpa Lerp, ikan akan snap langsung → terlihat kaku
        velocity = Vector2.Lerp(velocity, targetVelocity, Time.deltaTime * 4f);
    }

    /// <summary>
    /// Hitung gaya menjauh dari semua ikan tetangga yang terlalu dekat.
    /// KONSEP: Semakin dekat jaraknya, semakin besar gaya tolaknya.
    /// Ini disebut "inverse distance weighting".
    /// </summary>
    private Vector2 CalculateSeparation()
    {
        Vector2 avoidance = Vector2.zero;
        int neighbors = 0;

        foreach (Fish other in school.Fishes)
        {
            if (other == this || other == null) continue;

            float dist = Vector2.Distance(logicalPosition, other.LogicalPosition);

            if (dist < data.separationRadius && dist > 0.001f)
            {
                Vector2 awayDir = (logicalPosition - other.LogicalPosition).normalized;
                // strength: 1.0 ketika sangat dekat → 0.0 tepat di batas radius
                float strength = 1f - (dist / data.separationRadius);
                avoidance += awayDir * strength;
                neighbors++;
            }
        }

        return neighbors > 0 ? avoidance / neighbors : Vector2.zero;
    }

    // ── State: Scattering ─────────────────────────────────────

    private void UpdateScattering()
    {
        velocity = Vector2.Lerp(velocity,
                                scatterDirection * data.scatterSpeed,
                                Time.deltaTime * 8f);

        // Kalau sudah cukup jauh, perlahan berhenti
        float dist = Vector2.Distance(logicalPosition, school.SchoolCenter);
        if (dist >= data.scatterDistance)
            velocity = Vector2.Lerp(velocity, Vector2.zero, Time.deltaTime * 3f);
    }

    // ── State: Returning ─────────────────────────────────────

    private void UpdateReturning()
    {
        Vector2 toCenter = school.SchoolCenter - logicalPosition;
        float dist = toCenter.magnitude;

        if (dist > data.schoolRadius * 0.6f)
            velocity = Vector2.Lerp(velocity,
                                    toCenter.normalized * data.returnSpeed,
                                    Time.deltaTime * 4f);
        else
            state = FishState.Schooling; // Sudah kembali → mode normal
    }

    // ── Visual ────────────────────────────────────────────────

    private void UpdateFacingDirection()
    {
        if (spriteRenderer == null) return;
        if (Mathf.Abs(velocity.x) > 0.1f)
            spriteRenderer.flipX = velocity.x < 0f;
    }

    // ── Public API ────────────────────────────────────────────

    /// <summary>Dipanggil oleh FishSchool saat player mendekat.</summary>
    public void OnScatter(Vector2 threatPosition)
    {
        state = FishState.Scattering;

        // Arah dasar: menjauhi ancaman
        Vector2 awayDir = (logicalPosition - threatPosition).normalized;
        // Tambah variasi sudut → efek kipas berpencar
        float randomAngle = Random.Range(-data.scatterAngleVariation,
                                            data.scatterAngleVariation);
        scatterDirection = RotateVector(awayDir, randomAngle);
    }

    /// <summary>Dipanggil oleh FishSchool setelah returnDelay berlalu.</summary>
    public void OnReturn() => state = FishState.Returning;

    // ── Utility ───────────────────────────────────────────────

    /// <summary>
    /// Rotasi Vector2 sebesar 'degrees' derajat.
    /// Pakai rumus matriks rotasi 2D:
    ///   x' = x·cos(θ) - y·sin(θ)
    ///   y' = x·sin(θ) + y·cos(θ)
    /// </summary>
    private static Vector2 RotateVector(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(cos * v.x - sin * v.y,
                           sin * v.x + cos * v.y);
    }
}
