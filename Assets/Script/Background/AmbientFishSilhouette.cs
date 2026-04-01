using UnityEngine;

public class AmbientFishSilhouette : MonoBehaviour
{
    [Header("Optional Sprite Variants")]
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private Sprite[] spriteVariants;
    [SerializeField] private bool randomFlipY = false;

    private Vector2 moveDirection;
    private float moveSpeed;
    private float lifetime;
    private float elapsedLifetime;
    private float fadeInDuration;
    private float fadeOutDuration;
    private float bobAmplitude;
    private float bobFrequency;
    private float bobTimer;
    private Vector3 startPosition;
    private SpriteRenderer[] childRenderers;
    private Color[] originalColors;

    public void Initialize(
        Vector2 direction,
        float speed,
        float maxLifetime,
        float scaleMultiplier,
        int sortingOrder,
        float fadeIn,
        float fadeOut,
        float bobAmp,
        float bobFreq)
    {
        moveDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.left;
        moveSpeed = Mathf.Max(0f, speed);
        lifetime = Mathf.Max(0.1f, maxLifetime);
        fadeInDuration = Mathf.Max(0f, fadeIn);
        fadeOutDuration = Mathf.Max(0f, fadeOut);
        bobAmplitude = Mathf.Max(0f, bobAmp);
        bobFrequency = Mathf.Max(0f, bobFreq);
        bobTimer = Random.Range(0f, 10f);
        startPosition = transform.position;

        transform.localScale = new Vector3(
            Mathf.Abs(transform.localScale.x) * Mathf.Sign(moveDirection.x) * scaleMultiplier,
            Mathf.Abs(transform.localScale.y) * scaleMultiplier,
            Mathf.Abs(transform.localScale.z));
        ApplyRandomSpriteVariant();

        childRenderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[childRenderers.Length];

        for (int i = 0; i < childRenderers.Length; i++)
        {
            originalColors[i] = childRenderers[i].color;
            SetRendererAlpha(childRenderers[i], 0f);
            childRenderers[i].sortingOrder = sortingOrder;
        }
    }

    private void Update()
    {
        elapsedLifetime += Time.deltaTime;

        Vector3 horizontalOffset = (Vector3)(moveDirection * moveSpeed * elapsedLifetime);
        float bobOffset = bobAmplitude > 0f
            ? Mathf.Sin((bobTimer + elapsedLifetime) * bobFrequency) * bobAmplitude
            : 0f;

        transform.position = startPosition + horizontalOffset + Vector3.up * bobOffset;
        UpdateFade();

        if (elapsedLifetime >= lifetime)
            Destroy(gameObject);
    }

    private void ApplyRandomSpriteVariant()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<SpriteRenderer>();

        if (targetRenderer != null && spriteVariants != null && spriteVariants.Length > 0)
            targetRenderer.sprite = spriteVariants[Random.Range(0, spriteVariants.Length)];

        if (randomFlipY && targetRenderer != null && Random.value > 0.5f)
            targetRenderer.flipY = true;
    }

    private void UpdateFade()
    {
        if (childRenderers == null || childRenderers.Length == 0)
            return;

        float alpha = 1f;

        if (fadeInDuration > 0f && elapsedLifetime < fadeInDuration)
            alpha = Mathf.Clamp01(elapsedLifetime / fadeInDuration);

        if (fadeOutDuration > 0f && elapsedLifetime > lifetime - fadeOutDuration)
        {
            float fadeOutElapsed = elapsedLifetime - (lifetime - fadeOutDuration);
            alpha = Mathf.Min(alpha, 1f - Mathf.Clamp01(fadeOutElapsed / fadeOutDuration));
        }

        for (int i = 0; i < childRenderers.Length; i++)
            SetRendererAlpha(childRenderers[i], alpha);
    }

    private void SetRendererAlpha(SpriteRenderer renderer, float alphaMultiplier)
    {
        if (renderer == null)
            return;

        int index = System.Array.IndexOf(childRenderers, renderer);
        Color baseColor = index >= 0 && index < originalColors.Length ? originalColors[index] : renderer.color;
        renderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alphaMultiplier);
    }
}
