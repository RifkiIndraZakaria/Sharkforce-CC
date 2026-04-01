using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PlayerLight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light2D spotlight;
    [SerializeField] private PlayerWaterPhysics waterPhysics;
    [SerializeField] private Transform normalRoot; // untuk arah cahaya

    [Header("Kedalaman")]
    [SerializeField] private float depthLightStart = -2f;  // Y mulai lampu menyala
    [SerializeField] private float depthLightFull = -6f;  // Y lampu maksimal terang

    [Header("Cahaya")]
    [SerializeField] private float maxIntensity = 1.5f;
    [SerializeField] private float outerRadius = 5f;
    [SerializeField] private float transitionSpeed = 3f;
    [SerializeField] private Color lightColor = new Color(1f, 0.96f, 0.8f, 1f);

    private float currentIntensity = 0f;
    private PlayerReferenceBinder referenceBinder;
    //private bool isFacingRight = false;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        ResolveReferences();
    }

    private void Start()
    {
        if (spotlight == null)
            return;

        spotlight.intensity = 0f;
        spotlight.color = lightColor;
    }

    private void Update()
    {
        if (spotlight == null || waterPhysics == null || normalRoot == null)
        {
            ResolveReferences();
            if (spotlight == null || waterPhysics == null || normalRoot == null)
                return;
        }

        if (waterPhysics.IsInWater)
            UpdateLightIntensity();
        else
            FadeOutLight();

        UpdateLightDirection();
    }

    private void UpdateLightIntensity()
    {
        float depth = transform.position.y;
        float t = Mathf.InverseLerp(depthLightStart, depthLightFull, depth);
        float target = Mathf.Clamp01(t) * maxIntensity;

        currentIntensity = Mathf.Lerp(currentIntensity, target,
                                  Time.deltaTime * transitionSpeed);
        spotlight.intensity = currentIntensity;
        spotlight.pointLightOuterRadius = Mathf.Lerp(2f, outerRadius,
                                          Mathf.Clamp01(t));
    }

    private void FadeOutLight()
    {
        currentIntensity = Mathf.Lerp(currentIntensity, 0f,
                              Time.deltaTime * transitionSpeed);
        spotlight.intensity = currentIntensity;
    }

    private void UpdateLightDirection()
    {
        bool facingRight = normalRoot.localScale.x < 0f;

        // Balik nilai angle
        float angle = facingRight ? 90f : -270f;
        spotlight.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void ResolveReferences()
    {
        if (referenceBinder == null)
            referenceBinder = GetComponent<PlayerReferenceBinder>();

        if (spotlight == null)
            spotlight = referenceBinder != null
                ? referenceBinder.PlayerLight
                : GetComponentInChildren<Light2D>(true);

        if (waterPhysics == null)
            waterPhysics = referenceBinder != null
                ? referenceBinder.PlayerWaterPhysics
                : GetComponent<PlayerWaterPhysics>();

        if (normalRoot == null)
            normalRoot = referenceBinder != null
                ? referenceBinder.NormalRoot
                : transform;
    }
}
