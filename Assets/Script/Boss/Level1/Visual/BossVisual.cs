using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class BossVisual : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private SpriteRenderer hullRenderer;
    [SerializeField] private SpriteRenderer craneRenderer;
    [SerializeField] private SpriteRenderer coreRenderer;

    [Header("Hint UI")]
    [SerializeField] private GameObject dashHintUI; // "DASH!" text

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
    [SerializeField] private Transform particlePos;

    // --- MODIFIKASI: Menggunakan Prefab ---
    [Header("Charging Effects")]
    [Tooltip("Masukkan PREFAB partikel penyedot energi ke sini")]
    [SerializeField] private GameObject energyGatherPrefab;
    [SerializeField] private Color normalCoreColor = Color.white;
    [SerializeField] private Color warningCoreColor = new Color(1f, 0.2f, 0.2f); // Merah bahaya

    private float glowTimer = 0f;
    private bool isCharging = false;
    private Vector3 originalCorePos;

    // Variabel untuk menyimpan partikel yang sedang aktif
    private GameObject activeEnergyParticle;

    private void Start()
    {
        if (smokeParticle != null) smokeParticle.Play();
        if (thrusterFire != null) thrusterFire.Play();

        if (coreRenderer != null)
        {
            originalCorePos = coreRenderer.transform.localPosition;
        }
    }

    private void Update()
    {
        // Core berdenyut lambat normal (Hanya jika TIDAK sedang charging)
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
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        Color[] originals = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
            originals[i] = renderers[i].color;

        for (int f = 0; f < 2; f++)
        {
            foreach (var r in renderers) r.color = Color.white;
            yield return new WaitForSeconds(0.08f);

            for (int i = 0; i < renderers.Length; i++)
                renderers[i].color = originals[i];
            yield return new WaitForSeconds(0.08f);
        }
    }

    public IEnumerator CoreCharging(float duration)
    {
        isCharging = true;

        if (dashHintUI != null) dashHintUI.SetActive(true);

        // Instantiate Prefab Partikel Energi
        ParticleSystem activePS = null; // Tambahkan variabel penyimpan komponen partikel
        if (energyGatherPrefab != null && activeEnergyParticle == null && coreRenderer != null)
        {
            activeEnergyParticle = Instantiate(energyGatherPrefab, particlePos.position, Quaternion.identity, coreRenderer.transform);
            activePS = activeEnergyParticle.GetComponent<ParticleSystem>();
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            // Variabel t akan bernilai 0 di awal, dan perlahan menjadi 1 di akhir durasi
            float t = elapsed / duration;

            // --- 1. Animasi Kedip Cepat Bahaya (Dari kode sebelumnya) ---
            float ping = Mathf.PingPong(elapsed * 10f, 1f);

            if (coreRenderer != null)
                coreRenderer.color = Color.Lerp(normalCoreColor, warningCoreColor, ping);

            if (coreLight != null)
            {
                coreLight.color = Color.Lerp(normalCoreColor, warningCoreColor, ping);
                coreLight.intensity = Mathf.Lerp(glowMaxIntensity, glowMaxIntensity * 1.5f, ping);
            }

            // --- 2. EFEK PARTIKEL SEMAKIN INTENS ---
            if (activePS != null)
            {
                var main = activePS.main;
                // simulationSpeed membuat partikel bergerak dan muncul lebih cepat.
                // Dimulai dari kecepatan 0.5x (lambat) merambat naik hingga 3x lipat (sangat cepat) di akhir durasi.
                main.simulationSpeed = Mathf.Lerp(0.5f, 3f, t);

                var emission = activePS.emission;
                // Jumlah partikel yang keluar juga ditambah, dari 20 ke 100 partikel/detik
                emission.rateOverTime = Mathf.Lerp(20f, 100f, t);
            }

            yield return null;
        }

        ResetChargeVisual();
    }

    public void SetThrusterActive(bool isActive)
    {
        if (thrusterFire == null) return;

        if (isActive && !thrusterFire.isPlaying)
            thrusterFire.Play();
        else if (!isActive && thrusterFire.isPlaying)
            thrusterFire.Stop();
    }

    public void ResetChargeVisual()
    {
        isCharging = false; // Kembalikan efek denyut normal

        if (dashHintUI != null) dashHintUI.SetActive(false);

        // Hancurkan partikel energi jika ada
        if (activeEnergyParticle != null)
        {
            Destroy(activeEnergyParticle);
            activeEnergyParticle = null;
        }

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

    private IEnumerator VulnerableGlow(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float ping = Mathf.PingPong(elapsed * 4f, 1f);
            coreRenderer.color = Color.Lerp(normalCoreColor, new Color(0.2f, 1f, 0.2f), ping);
            yield return null;
        }
        coreRenderer.color = normalCoreColor;
    }
}