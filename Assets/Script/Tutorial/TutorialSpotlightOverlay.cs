using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TutorialSpotlightOverlay : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField, Range(0f, 1f)] private float dimOpacity = 0.72f;
    [SerializeField] private float featherSize = 36f;

    [Header("Optimasi Performa")]
    [Tooltip("Batas maksimal ukuran tekstur agar tidak lag. Makin kecil makin ringan tapi sedikit blur.")]
    [SerializeField] private int maxTextureDimension = 256;

    [Header("Animasi")]
    [SerializeField] private float fadeDuration = 0.4f;

    private RawImage overlayImage;
    private RectTransform rectTransform;
    private Texture2D overlayTexture;
    private RectTransform target;
    private Vector2 padding;

    private Vector2 lastCenter;
    private float lastRadius;
    private Vector2 lastSize;
    private bool isVisible;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        overlayImage = GetComponent<RawImage>();
        if (overlayImage == null)
            overlayImage = gameObject.AddComponent<RawImage>();

        // Set color awal transparan untuk persiapan animasi Fade In
        overlayImage.color = new Color(1f, 1f, 1f, 0f);
        overlayImage.raycastTarget = false;
        gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!isVisible || target == null)
            return;

        RefreshIfNeeded();
    }

    public void Show(RectTransform focusTarget, Vector2 focusPadding)
    {
        if (focusTarget == null)
        {
            Hide();
            return;
        }

        target = focusTarget;
        padding = focusPadding;
        isVisible = true;
        gameObject.SetActive(true);

        Refresh(force: true);

        // Mainkan animasi Fade In
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeRoutine(0f, 1f));
    }

    public void Hide()
    {
        if (!isVisible) return;
        isVisible = false;
        target = null;

        if (gameObject.activeInHierarchy)
        {
            // Mainkan animasi Fade Out, matikan object setelah selesai
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeRoutine(overlayImage.color.a, 0f, () => {
                if (overlayImage != null) overlayImage.texture = null;
                gameObject.SetActive(false);
            }));
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private IEnumerator FadeRoutine(float startAlpha, float endAlpha, System.Action onComplete = null)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime; // Unscaled agar tetap jalan meski game di-pause
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            if (overlayImage != null)
                overlayImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(startAlpha, endAlpha, t));

            yield return null;
        }

        if (overlayImage != null)
            overlayImage.color = new Color(1f, 1f, 1f, endAlpha);

        onComplete?.Invoke();
    }

    private void RefreshIfNeeded()
    {
        if (!TryGetFocusCircle(out Vector2 center, out float radius, out Vector2 overlaySize))
            return;

        bool needsRefresh =
            (center - lastCenter).sqrMagnitude > 1f ||
            Mathf.Abs(radius - lastRadius) > 1f ||
            (overlaySize - lastSize).sqrMagnitude > 1f;

        if (needsRefresh)
            Refresh(force: false);
    }

    private void Refresh(bool force)
    {
        if (!TryGetFocusCircle(out Vector2 center, out float radius, out Vector2 overlaySize))
        {
            Hide();
            return;
        }

        lastCenter = center;
        lastRadius = radius;
        lastSize = overlaySize;

        // OPTIMASI: Hitung rasio skala agar jumlah pixel maksimal hanya sebesar maxTextureDimension
        float scale = 1f;
        if (overlaySize.x > maxTextureDimension || overlaySize.y > maxTextureDimension)
        {
            scale = maxTextureDimension / Mathf.Max(overlaySize.x, overlaySize.y);
        }

        int textureWidth = Mathf.Max(16, Mathf.RoundToInt(overlaySize.x * scale));
        int textureHeight = Mathf.Max(16, Mathf.RoundToInt(overlaySize.y * scale));

        EnsureTexture(textureWidth, textureHeight);
        UpdateTexture(center, radius, overlaySize);
    }

    private bool TryGetFocusCircle(out Vector2 center, out float radius, out Vector2 overlaySize)
    {
        center = Vector2.zero;
        radius = 0f;
        overlaySize = rectTransform != null ? rectTransform.rect.size : Vector2.zero;

        if (target == null || rectTransform == null || overlaySize.x <= 0f || overlaySize.y <= 0f)
            return false;

        Vector3[] worldCorners = new Vector3[4];
        target.GetWorldCorners(worldCorners);

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);

        for (int i = 0; i < worldCorners.Length; i++)
        {
            Vector2 localPoint = rectTransform.InverseTransformPoint(worldCorners[i]);
            min = Vector2.Min(min, localPoint);
            max = Vector2.Max(max, localPoint);
        }

        center = (min + max) * 0.5f;
        Vector2 size = max - min;
        radius = Mathf.Max(size.x + padding.x * 2f,
                           size.y + padding.y * 2f) * 0.5f;
        return true;
    }

    private void EnsureTexture(int width, int height)
    {
        if (overlayTexture != null &&
            overlayTexture.width == width &&
            overlayTexture.height == height)
            return;

        if (overlayTexture != null)
            Destroy(overlayTexture);

        overlayTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        overlayTexture.wrapMode = TextureWrapMode.Clamp;
        overlayTexture.filterMode = FilterMode.Bilinear; // Ini yang bikin tekstur kecil tetap halus di layar besar
        overlayImage.texture = overlayTexture;
    }

    private void UpdateTexture(Vector2 center, float radius, Vector2 overlaySize)
    {
        if (overlayTexture == null)
            return;

        Color[] pixels = new Color[overlayTexture.width * overlayTexture.height];

        // Tetap gunakan batas ukuran asli (overlaySize) agar kalkulasi lingkaran presisi
        float xMin = -overlaySize.x * 0.5f;
        float xMax = overlaySize.x * 0.5f;
        float yMin = -overlaySize.y * 0.5f;
        float yMax = overlaySize.y * 0.5f;

        for (int y = 0; y < overlayTexture.height; y++)
        {
            float yLerp = overlayTexture.height <= 1 ? 0f : y / (float)(overlayTexture.height - 1);
            float localY = Mathf.Lerp(yMin, yMax, yLerp);

            for (int x = 0; x < overlayTexture.width; x++)
            {
                float xLerp = overlayTexture.width <= 1 ? 0f : x / (float)(overlayTexture.width - 1);
                float localX = Mathf.Lerp(xMin, xMax, xLerp);

                float distance = Vector2.Distance(new Vector2(localX, localY), center);
                float alpha = Mathf.Clamp01((distance - radius) /
                              Mathf.Max(1f, featherSize)) * dimOpacity;

                pixels[(y * overlayTexture.width) + x] = new Color(0f, 0f, 0f, alpha);
            }
        }

        overlayTexture.SetPixels(pixels);
        overlayTexture.Apply(updateMipmaps: false);
    }
}