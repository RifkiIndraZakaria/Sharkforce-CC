using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PressureGaugeUI : MonoBehaviour
{
    [Header("Jarum")]
    [SerializeField] private RectTransform needleTransform; // jarum penunjuk
    [SerializeField] private float minAngle = 120f; // sudut jarum saat 0%
    [SerializeField] private float maxAngle = -120f; // sudut jarum saat 100%
    [SerializeField] private float smoothSpeed = 5f;

    [Header("Warna Zone")]
    [SerializeField] private Image gaugeColorIndicator; // lingkaran warna
    [SerializeField] private Color safeColor = Color.green;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color dangerColor = Color.red;

    [Header("Teks (opsional)")]
    [SerializeField] private TMP_Text pressureText;
    [SerializeField] private float maxPressureATM = 5f;

    // --- TAMBAHAN BARU: Pengaturan Glow ---
    [Header("Efek Glow Bahaya")]
    [SerializeField] private Image glowImage; // Masukkan objek GlowEffect ke sini
    [SerializeField] private float timeToTriggerGlow = 1.5f; // Detik sebelum glow muncul
    [SerializeField] private float glowPulseSpeed = 6f; // Kecepatan kedap-kedip

    private float currentPressurePercent; // Untuk menyimpan persentase tekanan saat ini
    private float dangerTimer = 0f; // Menghitung berapa lama di zona bahaya

    private float currentAngle;
    private float targetAngle;

    private void Awake()
    {
        currentAngle = minAngle;
        targetAngle = minAngle;

        if (needleTransform != null)
            needleTransform.localRotation = Quaternion.Euler(0f, 0f, minAngle);

        // Pastikan glow mati di awal
        if (glowImage != null)
        {
            Color startColor = glowImage.color;
            startColor.a = 0f;
            glowImage.color = startColor;
        }
    }

    private void Update()
    {
        // 1. Lerp jarum ke target
        currentAngle = Mathf.LerpAngle(currentAngle, targetAngle, Time.deltaTime * smoothSpeed);

        if (needleTransform != null)
            needleTransform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);

        // 2. Logika Glow Efek
        UpdateGlowEffect();
    }

    public void UpdateGauge(float pressurePercent)
    {
        // Simpan nilai untuk dipakai di Update()
        currentPressurePercent = pressurePercent;

        // Hitung sudut target jarum
        targetAngle = Mathf.Lerp(minAngle, maxAngle, pressurePercent);

        // Update warna indikator
        if (gaugeColorIndicator != null)
        {
            if (pressurePercent < 0.4f)
                gaugeColorIndicator.color = Color.Lerp(safeColor, warningColor, pressurePercent / 0.4f);
            else
                gaugeColorIndicator.color = Color.Lerp(warningColor, dangerColor, (pressurePercent - 0.4f) / 0.6f);
        }

        // Update teks ATM
        if (pressureText != null)
        {
            float atm = Mathf.Lerp(1f, maxPressureATM, pressurePercent);
            pressureText.text = $"{atm:F1} ATM";
        }
    }

    // --- TAMBAHAN BARU: Fungsi untuk mengontrol Glow ---
    private void UpdateGlowEffect()
    {
        // Pastikan glowImage dan indikator warnanya sudah terpasang
        if (glowImage == null || gaugeColorIndicator == null) return;

        // Cek jika sedang berada di zona warning (kuning) atau danger (merah)
        if (currentPressurePercent >= 0.4f)
        {
            dangerTimer += Time.deltaTime; // Tambah timer
        }
        else
        {
            // Jika turun ke zona aman, kurangi timer perlahan
            dangerTimer -= Time.deltaTime * 2f;
            dangerTimer = Mathf.Max(0f, dangerTimer);
        }

        // Jika sudah terlalu lama di zona bahaya
        if (dangerTimer >= timeToTriggerGlow)
        {
            // --- KUNCI PERUBAHAN ---
            // Ambil warna yang sama persis dengan warna indikator saat ini
            Color targetGlowColor = gaugeColorIndicator.color;

            // Buat nilai naik turun dari 0 hingga 1 menggunakan Sinus
            float pulse = (Mathf.Sin(Time.time * glowPulseSpeed) + 1f) / 2f;

            // Terapkan efek denyut ke transparansi (Alpha), batasi maksimal 70% (0.7f)
            targetGlowColor.a = pulse * 0.7f;

            // Pasang warna ke efek glow
            glowImage.color = targetGlowColor;
        }
        else
        {
            // Pudar perlahan (Fade out) saat player kembali aman
            Color fadeColor = glowImage.color;
            fadeColor.a = Mathf.Lerp(fadeColor.a, 0f, Time.deltaTime * 5f);
            glowImage.color = fadeColor;
        }
    }
}