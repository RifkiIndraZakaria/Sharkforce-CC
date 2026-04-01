using UnityEngine;

public class PlayerWaterSplash : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject splashParticlePrefab;

    [Header("References")]
    [SerializeField] private WaterSurfaceEffect waterSurface;
    [SerializeField] private AudioClip sfxSplash;

    [Header("Setting")]
    [SerializeField] private float minImpactSpeed = 3f;

    private Rigidbody2D rb;
    private PlayerWaterPhysics waterPhysics;
    private PlayerReferenceBinder referenceBinder;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        rb = referenceBinder != null ? referenceBinder.PlayerRigidbody : GetComponent<Rigidbody2D>();
        waterPhysics = referenceBinder != null ? referenceBinder.PlayerWaterPhysics : GetComponent<PlayerWaterPhysics>();

        if (waterSurface == null)
            waterSurface = referenceBinder != null
                ? referenceBinder.WaterSurfaceEffect
                : FindFirstObjectByType<WaterSurfaceEffect>();
    }

    public void OnEnterWater(Vector2 splashPosition)
    {
        if (rb == null)
            return;

        float impactSpeed = Mathf.Abs(rb.linearVelocity.y);
        if (impactSpeed < minImpactSpeed) return;

        SoundManager.Instance?.PlaySFX(sfxSplash);
        SpawnSplash(splashPosition);

        float clampedForce = Mathf.Clamp(impactSpeed, 0f, 3f);
        waterSurface?.Splash(splashPosition.x, clampedForce);
    }

    private void SpawnSplash(Vector2 position)
    {
        if (splashParticlePrefab == null) return;
        Instantiate(splashParticlePrefab, position, Quaternion.identity);
    }
}
