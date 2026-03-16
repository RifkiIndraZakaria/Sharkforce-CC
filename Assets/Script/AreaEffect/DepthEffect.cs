using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

public class DepthEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image gradientBottom;
    [SerializeField] private Image vignette;
    [SerializeField] private Transform player;
    [SerializeField] private PlayerWaterPhysics waterPhysics;

    [Header("Global Light")]
    [SerializeField] private Light2D globalLight;
    [SerializeField] private float minGlobalIntensity = 0.05f; // kegelapan maksimal

    [Header("Gradient bawah")]
    [SerializeField] private float depthStart = 0f;   // Y player mulai menggelap
    [SerializeField] private float depthMax = -10f; // Y player paling gelap
    [SerializeField] private float maxDarkness = 0.85f; // alpha maksimal (0-1)
    [SerializeField] private Color darkColor = Color.black;

    [Header("Vignette")]
    [SerializeField] private float vignetteAlpha = 0.6f;  // kekuatan vignette
    [SerializeField] private float vignetteSpeed = 2f;    // kecepatan fade in/out

    [Header("Transisi")]
    [SerializeField] private float transitionSpeed = 3f;

    private float currentDarkness = 0f;
    private float currentVignette = 0f;
    private Texture2D vignetteTexture;

    private void Start()
    {
        GenerateVignetteTexture();
        GenerateGradientTexture();
    }

    private void Update()
    {
        UpdateDepthDarkness();
        UpdateVignette();
    }

    private void UpdateDepthDarkness()
    {
        float targetDarkness = 0f;

        if (waterPhysics.IsInWater)
        {
            float depth = player.position.y;
            float t = Mathf.InverseLerp(depthStart, depthMax, depth);
            targetDarkness = Mathf.Clamp01(t) * maxDarkness;

            // Global Light menggelap seiring kedalaman
            float targetGlobal = Mathf.Lerp(1f, minGlobalIntensity, Mathf.Clamp01(t));
            globalLight.intensity = Mathf.Lerp(globalLight.intensity, targetGlobal,
                                    Time.deltaTime * transitionSpeed);
        }
        else
        {
            // Kembali terang saat di atas air
            globalLight.intensity = Mathf.Lerp(globalLight.intensity, 1f,
                                    Time.deltaTime * transitionSpeed);
        }

        currentDarkness = Mathf.Lerp(currentDarkness, targetDarkness,
                          Time.deltaTime * transitionSpeed);
        Color c = darkColor;
        c.a = currentDarkness;
        gradientBottom.color = c;
    }

    private void UpdateVignette()
    {
        float targetVignette = waterPhysics.IsInWater ? vignetteAlpha : 0f;

        currentVignette = Mathf.Lerp(currentVignette, targetVignette,
                          Time.deltaTime * vignetteSpeed);

        Color c = vignette.color;
        c.a = currentVignette;
        vignette.color = c;
    }

    private void GenerateVignetteTexture()
    {
        // Buat texture vignette secara prosedural
        int size = 256;
        vignetteTexture = new Texture2D(size, size);
        vignetteTexture.name = "VignetteTexture";

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDist = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float normalized = Mathf.Clamp01(dist / maxDist);

                // Tepi gelap, tengah transparan
                float alpha = Mathf.Pow(normalized, 1.5f);
                vignetteTexture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
            }
        }

        vignetteTexture.Apply();

        // Apply ke Image vignette
        vignette.sprite = Sprite.Create(
            vignetteTexture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f)
        );
    }

    private void GenerateGradientTexture()
    {
        int width = 2;   // cukup 2 pixel lebar
        int height = 256;
        Texture2D gradTex = new Texture2D(width, height);
        gradTex.name = "GradientTexture";

        for (int y = 0; y < height; y++)
        {
            // Bawah gelap, atas transparan
            float alpha = Mathf.Pow(1f - (float)y / height, 1.5f);
            Color c = new Color(0f, 0f, 0f, alpha);
            gradTex.SetPixel(0, y, c);
            gradTex.SetPixel(1, y, c);
        }

        gradTex.Apply();

        gradientBottom.sprite = Sprite.Create(
            gradTex,
            new Rect(0, 0, width, height),
            new Vector2(0.5f, 0.5f)
        );
    }

    private void OnDestroy()
    {
        if (vignetteTexture != null)
            Destroy(vignetteTexture);
    }
}
