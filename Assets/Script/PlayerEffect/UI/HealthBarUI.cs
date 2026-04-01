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
