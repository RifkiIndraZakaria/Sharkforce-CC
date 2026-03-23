using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class BossVisual : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private SpriteRenderer hullRenderer;
    [SerializeField] private SpriteRenderer craneRenderer;
    [SerializeField] private SpriteRenderer coreRenderer;

    [Header("Damaged Sprites")]
    [SerializeField] private Sprite hullDamagedSprite;
    [SerializeField] private Sprite craneDestroyedSprite;

    [Header("Core Glow Normal")]
    [SerializeField] private Light2D coreLight;
    [SerializeField] private float glowMinIntensity = 0.5f;
    [SerializeField] private float glowMaxIntensity = 2f;
    [SerializeField] private float glowSpeed = 2f;

    [Header("Particles")]
    [SerializeField] private ParticleSystem smokeParticle;
    [SerializeField] private ParticleSystem thrusterFire;

    // --- TAMBAHAN BARU UNTUK EFEK CHARGING ---
    [Header("Charging Effects")]
    [SerializeField] private ParticleSystem energyGatherParticles; // Partikel energi tersedot
    [SerializeField] private Color normalCoreColor = Color.white;
    [SerializeField] private Color warningCoreColor = new Color(1f, 0.2f, 0.2f); // Merah bahaya
    [SerializeField] private float maxVibrationAmount = 0.15f; // Seberapa kencang core bergetar

    private float glowTimer = 0f;
    private bool isCharging = false; // Flag agar efek denyut normal mati saat charging

    private void Start()
    {
        smokeParticle?.Play();
        thrusterFire?.Play();
    }

    private void Update()
    {
        // Core berdenyut normal (Hanya jika TIDAK sedang charging)
        if (coreLight != null && !isCharging)
        {
            glowTimer += Time.deltaTime * glowSpeed;
            float t = (Mathf.Sin(glowTimer) + 1f) / 2f;
            coreLight.intensity = Mathf.Lerp(glowMinIntensity, glowMaxIntensity, t);
        }
    }

    public void DestroyCrane()
    {
        if (craneRenderer != null && craneDestroyedSprite != null)
            craneRenderer.sprite = craneDestroyedSprite;
    }

    public void SetHullDamaged()
    {
        if (hullRenderer != null && hullDamagedSprite != null)
            hullRenderer.sprite = hullDamagedSprite;
    }

    public IEnumerator FlashDamage()
    {
        SpriteRenderer[] renderers =
            GetComponentsInChildren<SpriteRenderer>();
        Color[] originals = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
            originals[i] = renderers[i].color;

        for (int f = 0; f < 2; f++)
        {
            foreach (var r in renderers)
                r.color = Color.white;
            yield return new WaitForSeconds(0.08f);

            for (int i = 0; i < renderers.Length; i++)
                renderers[i].color = originals[i];
            yield return new WaitForSeconds(0.08f);
        }
    }

    // --- MODIFIKASI: Efek Charging Super Epik ---
    public IEnumerator CoreCharging(float duration)
    {
        isCharging = true; // Matikan denyut normal

        // Nyalakan partikel energi
        if (energyGatherParticles != null) energyGatherParticles.Play();

        // Simpan posisi asli sprite core untuk efek getaran
        Vector3 originalCorePos = coreRenderer != null ? coreRenderer.transform.localPosition : Vector3.zero;

        float elapsed = 0f;

        // Mulai memutar suara efek charging yang melengking (opsional jika kamu punya SoundManager)
        // SoundManager.Instance?.PlaySFX(chargeSound);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            // Menggunakan t * t (Ease-In) agar efeknya memuncak secara eksponensial di akhir
            float t = elapsed / duration;
            float curveT = t * t;

            // 1. Lampu semakin terang
            if (coreLight != null)
            {
                coreLight.intensity = Mathf.Lerp(glowMaxIntensity, glowMaxIntensity * 5f, curveT);
                coreLight.color = Color.Lerp(normalCoreColor, warningCoreColor, curveT);
            }

            // 2. Transisi warna Sprite Core
            if (coreRenderer != null)
            {
                coreRenderer.color = Color.Lerp(normalCoreColor, warningCoreColor, curveT);

                // 3. Efek Getaran (Shake) yang semakin kencang
                float currentVibration = Mathf.Lerp(0f, maxVibrationAmount, curveT);
                Vector3 randomOffset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f).normalized * currentVibration;
                coreRenderer.transform.localPosition = originalCorePos + randomOffset;
            }

            yield return null;
        }

        // --- RESET setelah selesai charge ---
        isCharging = false;
        if (energyGatherParticles != null) energyGatherParticles.Stop();

        if (coreRenderer != null)
        {
            coreRenderer.transform.localPosition = originalCorePos;
            coreRenderer.color = normalCoreColor;
        }

        if (coreLight != null)
        {
            coreLight.color = normalCoreColor;
        }
    }

    // --- FUNGSI BARU UNTUK MENGONTROL THRUSTER ---
    public void SetThrusterActive(bool isActive)
    {
        if (thrusterFire == null) return;

        if (isActive && !thrusterFire.isPlaying)
        {
            thrusterFire.Play();
        }
        else if (!isActive && thrusterFire.isPlaying)
        {
            thrusterFire.Stop();
        }
    }
}