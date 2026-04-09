using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image barImage;

    [Header("Warna")]
    [SerializeField] private Color colorHigh = new Color(0.2f, 0.8f, 0.2f);
    [SerializeField] private Color colorMid = new Color(1f, 0.7f, 0f);
    [SerializeField] private Color colorLow = new Color(0.9f, 0.1f, 0.1f);

    [Header("Glow Efek")]
    [SerializeField] private Image glowImage; // Masukkan objek HealthGlow ke sini
    [SerializeField] private float glowThreshold = 0.5f; // Batas HP (50%) untuk mulai glow
    [SerializeField] private float criticalThreshold = 0.25f; // Batas HP (25%) untuk denyut cepat
    [SerializeField] private float pulseSpeedMid = 3f; // Kecepatan kedip saat kuning
    [SerializeField] private float pulseSpeedLow = 8f; // Kecepatan kedip saat merah (kritis)

    [Header("Animasi")]
    [SerializeField] private float smoothSpeed = 5f;

    private float targetFill = 1f;
    private float currentFill = 1f;
    private Material mat;
    private PlayerHealth playerHealth;
    private bool isBound;

    private static readonly int FillAmountID = Shader.PropertyToID("_FillAmount");
    private static readonly int FillColorID = Shader.PropertyToID("_FillColor");

    private void OnEnable()
    {
        TryBind();
    }

    private void Start()
    {
        if (barImage == null)
            return;

        mat = new Material(barImage.material);
        barImage.material = mat;

        // Set nilai awal supaya bar tidak langsung kosong
        mat.SetFloat(FillAmountID, 1f);
        mat.SetColor(FillColorID, colorHigh);
        // Pastikan glow mati di awal
        if (glowImage != null)
        {
            Color startColor = glowImage.color;
            startColor.a = 0f;
            glowImage.color = startColor;
        }
        RefreshImmediate();
    }

    private void Update()
    {
        if (!isBound)
            TryBind();

        if (mat == null)
            return;

        currentFill = Mathf.Lerp(currentFill, targetFill,
                      Time.deltaTime * smoothSpeed);

        mat.SetFloat(FillAmountID, currentFill);
        mat.SetColor(FillColorID, GetHealthColor(currentFill));

        UpdateGlowEffect();
    }

    public void UpdateHealthBar(float healthPercent)
    {
        targetFill = Mathf.Clamp01(healthPercent);
    }

    private Color GetHealthColor(float percent)
    {
        if (percent > 0.5f)
            return Color.Lerp(colorMid, colorHigh, (percent - 0.5f) * 2f);
        else
            return Color.Lerp(colorLow, colorMid, percent * 2f);
    }

    private void UpdateGlowEffect()
    {
        if (glowImage == null) return;

        // Jika HP berada di bawah threshold (contoh: 50%)
        if (currentFill <= glowThreshold)
        {
            // Tentukan kecepatan denyut. Makin rendah HP, makin cepat.
            float currentPulseSpeed = currentFill <= criticalThreshold ? pulseSpeedLow : pulseSpeedMid;

            // Salin warna bar darah saat ini (kuning atau merah)
            Color targetGlowColor = GetHealthColor(currentFill);

            // Buat efek denyut naik turun (0 sampai 1)
            float pulse = (Mathf.Sin(Time.time * currentPulseSpeed) + 1f) / 2f;

            // Batasi opacity agar tidak terlalu menutupi layar (maksimal 60%)
            targetGlowColor.a = pulse * 0.6f;

            glowImage.color = targetGlowColor;
        }
        else
        {
            // Pudar perlahan jika darah kembali penuh (misal setelah ambil item heal)
            Color fadeColor = glowImage.color;
            fadeColor.a = Mathf.Lerp(fadeColor.a, 0f, Time.deltaTime * 5f);
            glowImage.color = fadeColor;
        }
    }

    private void OnDestroy()
    {
        Unbind();

        if (mat != null)
            Destroy(mat);
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Unbind()
    {
        if (isBound && playerHealth != null)
            playerHealth.onHealthChanged.RemoveListener(UpdateHealthBar);

        isBound = false;
        playerHealth = null;
    }

    private void TryBind()
    {
        if (isBound)
            return;

        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth == null)
            return;

        playerHealth.onHealthChanged.AddListener(UpdateHealthBar);
        isBound = true;
        UpdateHealthBar(playerHealth.HealthPercent);
    }

    private void RefreshImmediate()
    {
        if (playerHealth != null)
            UpdateHealthBar(playerHealth.HealthPercent);
    }
}
