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

    [Header("Animasi")]
    [SerializeField] private float smoothSpeed = 5f;

    private float targetFill = 1f;
    private float currentFill = 1f;
    private Material mat;

    private static readonly int FillAmountID = Shader.PropertyToID("_FillAmount");
    private static readonly int FillColorID = Shader.PropertyToID("_FillColor");

    private void Start()
    {
        mat = new Material(barImage.material);
        barImage.material = mat;

        // Set nilai awal supaya bar tidak langsung kosong
        mat.SetFloat(FillAmountID, 1f);
        mat.SetColor(FillColorID, colorHigh);
    }

    private void Update()
    {
        currentFill = Mathf.Lerp(currentFill, targetFill,
                      Time.deltaTime * smoothSpeed);

        mat.SetFloat(FillAmountID, currentFill);
        mat.SetColor(FillColorID, GetHealthColor(currentFill));
    }

    public void UpdateHealthBar(float healthPercent)
    {
        targetFill = healthPercent;
    }

    private Color GetHealthColor(float percent)
    {
        if (percent > 0.5f)
            return Color.Lerp(colorMid, colorHigh, (percent - 0.5f) * 2f);
        else
            return Color.Lerp(colorLow, colorMid, percent * 2f);
    }

    private void OnDestroy()
    {
        if (mat != null)
            Destroy(mat);
    }
}