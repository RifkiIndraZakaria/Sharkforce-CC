using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class LowHealthEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Image vignetteImage;  // Image merah di tepi layar

    [Header("Threshold")]
    [SerializeField] private float lowHealthThreshold = 0.4f; // mulai efek di 40%
    [SerializeField] private float criticalThreshold = 0.2f; // efek kritis di 20%

    [Header("Vignette")]
    [SerializeField] private float maxAlpha = 0.7f;
    [SerializeField] private float pulseSpeedNormal = 1.2f; // detak normal
    [SerializeField] private float pulseSpeedCritical = 2.5f; // detak kritis

    [Header("Sound")]
    [SerializeField] private AudioClip heartbeatNormal;   // detak normal
    [SerializeField] private AudioClip heartbeatFast;     // detak cepat

    private float currentAlpha = 0f;
    private float targetAlpha = 0f;
    private float pulseTimer = 0f;
    private float currentPulseSpeed;
    private bool isLowHealth = false;
    private bool isCritical = false;
    private Coroutine heartbeatCoroutine;
    private PlayerReferenceBinder referenceBinder;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        ResolveReferences();
        GenerateVignetteTexture();

        if (vignetteImage != null)
        {
            Color c = vignetteImage.color;
            c.a = 0f;
            vignetteImage.color = c;
        }
    }

    private void Update()
    {
        if (playerHealth == null || vignetteImage == null)
        {
            ResolveReferences();
            if (playerHealth == null || vignetteImage == null)
                return;
        }

        if (playerHealth.IsDead)
        {
            StopEffect();
            return;
        }

        float hp = playerHealth.HealthPercent;

        UpdateEffectState(hp);
        UpdateVignette(hp);
    }

    private void UpdateEffectState(float hp)
    {
        bool wasLowHealth = isLowHealth;
        bool wasCritical = isCritical;

        isLowHealth = hp <= lowHealthThreshold;
        isCritical = hp <= criticalThreshold;

        if (isLowHealth && !wasLowHealth)
            StartEffect();

        if (!isLowHealth && wasLowHealth)
            StopEffect();

        if (isCritical && !wasCritical)
            EscalateToCritical();

        if (!isCritical && wasCritical && isLowHealth)
            ReturnToNormal();
    }

    private void UpdateVignette(float hp)
    {
        if (!isLowHealth)
        {
            currentAlpha = Mathf.Lerp(currentAlpha, 0f, Time.deltaTime * 3f);
            SetVignetteAlpha(currentAlpha);
            return;
        }

        float t = Mathf.InverseLerp(lowHealthThreshold, 0f, hp);
        float baseAlpha = Mathf.Lerp(0.2f, maxAlpha, t);

        pulseTimer += Time.deltaTime * currentPulseSpeed;
        float pulse = (Mathf.Sin(pulseTimer * Mathf.PI * 2f) + 1f) / 2f;

        targetAlpha = Mathf.Lerp(baseAlpha * 0.3f, baseAlpha, pulse);
        currentAlpha = Mathf.Lerp(currentAlpha, targetAlpha, Time.deltaTime * 10f);

        SetVignetteAlpha(currentAlpha);
    }

    private void SetVignetteAlpha(float alpha)
    {
        if (vignetteImage == null) return;
        Color c = vignetteImage.color;
        c.a = Mathf.Clamp01(alpha);
        vignetteImage.color = c;
    }

    private void StartEffect()
    {
        currentPulseSpeed = pulseSpeedNormal;

        if (heartbeatCoroutine != null)
            StopCoroutine(heartbeatCoroutine);

        heartbeatCoroutine = StartCoroutine(HeartbeatSound(false));
    }

    private void StopEffect()
    {
        isLowHealth = false;
        isCritical = false;

        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
            heartbeatCoroutine = null;
        }
    }

    private void EscalateToCritical()
    {
        currentPulseSpeed = pulseSpeedCritical;

        if (heartbeatCoroutine != null)
            StopCoroutine(heartbeatCoroutine);

        heartbeatCoroutine = StartCoroutine(HeartbeatSound(true));
    }

    private void ReturnToNormal()
    {
        currentPulseSpeed = pulseSpeedNormal;

        if (heartbeatCoroutine != null)
            StopCoroutine(heartbeatCoroutine);

        heartbeatCoroutine = StartCoroutine(HeartbeatSound(false));
    }

    private IEnumerator HeartbeatSound(bool isFast)
    {
        while (isLowHealth && playerHealth != null && !playerHealth.IsDead)
        {
            AudioClip clip = isFast ? heartbeatFast : heartbeatNormal;
            float interval = isFast ? 0.4f : 0.8f;

            if (clip != null)
                SoundManager.Instance?.PlaySFX(clip);

            float hp = playerHealth.HealthPercent;
            float speedMult = Mathf.Lerp(1f, 0.4f,
                                 Mathf.InverseLerp(lowHealthThreshold,
                                 0f, hp));
            float actualInterval = interval * speedMult;

            yield return new WaitForSeconds(actualInterval);
        }
    }

    private void GenerateVignetteTexture()
    {
        if (vignetteImage == null || vignetteImage.sprite != null)
            return;

        int size = 256;
        Texture2D tex = new Texture2D(size, size);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxDist = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float normalized = Mathf.Clamp01(dist / maxDist);
                float alpha = Mathf.Pow(normalized, 1.5f);
                tex.SetPixel(x, y, new Color(1f, 0f, 0f, alpha));
            }
        }

        tex.Apply();
        vignetteImage.sprite = Sprite.Create(tex,
            new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private void ResolveReferences()
    {
        if (referenceBinder == null)
            referenceBinder = GetComponent<PlayerReferenceBinder>();

        if (playerHealth == null)
            playerHealth = referenceBinder != null
                ? referenceBinder.PlayerHealth
                : GetComponent<PlayerHealth>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (vignetteImage == null)
            vignetteImage = referenceBinder != null
                ? referenceBinder.LowHealthVignetteImage
                : GetComponent<Image>();

        if (vignetteImage == null)
            vignetteImage = GetComponentInChildren<Image>(true);

        referenceBinder?.RegisterLowHealthVignette(vignetteImage);
    }
}
