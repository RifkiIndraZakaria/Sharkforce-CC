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

    private float currentAngle;
    private float targetAngle;

    private void Awake()
    {
        currentAngle = minAngle;
        targetAngle = minAngle;

        if (needleTransform != null)
            needleTransform.localRotation =
                Quaternion.Euler(0f, 0f, minAngle);
    }

    private void Update()
    {
        // Lerp jarum ke target
        currentAngle = Mathf.LerpAngle(currentAngle, targetAngle,
                       Time.deltaTime * smoothSpeed);

        if (needleTransform != null)
            needleTransform.localRotation =
                Quaternion.Euler(0f, 0f, currentAngle);
    }

    public void UpdateGauge(float pressurePercent)
    {
        // Hitung sudut target jarum
        targetAngle = Mathf.Lerp(minAngle, maxAngle, pressurePercent);

        // Update warna indikator
        if (gaugeColorIndicator != null)
        {
            if (pressurePercent < 0.4f)
                gaugeColorIndicator.color = Color.Lerp(safeColor,
                    warningColor, pressurePercent / 0.4f);
            else
                gaugeColorIndicator.color = Color.Lerp(warningColor,
                    dangerColor, (pressurePercent - 0.4f) / 0.6f);
        }

        // Update teks ATM
        if (pressureText != null)
        {
            float atm = Mathf.Lerp(1f, maxPressureATM,
                                 pressurePercent);
            pressureText.text = $"{atm:F1} ATM";
        }
    }
}