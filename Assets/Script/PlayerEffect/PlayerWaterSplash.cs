using UnityEngine;

public class PlayerWaterSplash : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject splashParticlePrefab;
    [SerializeField] private GameObject ripplePrefab;

    [Header("References")]
    [SerializeField] private WaterSurfaceEffect waterSurface; // drag GameObject WaterSurface

    [Header("Setting")]
    [SerializeField] private float minImpactSpeed = 1f; // kecepatan minimum untuk trigger efek

    private Rigidbody2D rb;
    private PlayerWaterPhysics waterPhysics;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        waterPhysics = GetComponent<PlayerWaterPhysics>();
    }

    // Dipanggil dari PlayerWaterPhysics saat EnterWater
    public void OnEnterWater(Vector2 splashPosition)
    {
        float impactSpeed = Mathf.Abs(rb.linearVelocity.y);

        // Hanya spawn efek kalau kecepatan cukup
        if (impactSpeed < minImpactSpeed) return;

        SpawnSplash(splashPosition);
        SpawnRipple(splashPosition);

        // Trigger gelombang di permukaan air
        waterSurface?.Splash(splashPosition.x, impactSpeed);
    }

    private void SpawnSplash(Vector2 position)
    {
        if (splashParticlePrefab == null) return;
        Instantiate(splashParticlePrefab, position, Quaternion.identity);
    }

    private void SpawnRipple(Vector2 position)
    {
        if (ripplePrefab == null) return;
        Instantiate(ripplePrefab, position, Quaternion.identity);
    }
}
