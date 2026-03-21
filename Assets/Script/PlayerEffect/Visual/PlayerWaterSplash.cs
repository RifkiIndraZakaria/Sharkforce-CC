using UnityEngine;

public class PlayerWaterSplash : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject splashParticlePrefab;

    [Header("References")]
    [SerializeField] private WaterSurfaceEffect waterSurface; // drag GameObject WaterSurface
    [SerializeField] private AudioClip sfxSplash;

    [Header("Setting")]
    [SerializeField] private float minImpactSpeed = 3f; // kecepatan minimum untuk trigger efek

    private Rigidbody2D rb;
    private PlayerWaterPhysics waterPhysics;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        waterPhysics = GetComponent<PlayerWaterPhysics>();
    }

    // Dipanggil dari PlayerWaterPhysics saat EnterWater
    // Di WaterSplash.cs — method OnEnterWater
    public void OnEnterWater(Vector2 splashPosition)
    {
        float impactSpeed = Mathf.Abs(rb.linearVelocity.y);
        if (impactSpeed < minImpactSpeed) return;

        SoundManager.Instance?.PlaySFX(sfxSplash);
        SpawnSplash(splashPosition);

        // Clamp force supaya tidak terlalu besar
        float clampedForce = Mathf.Clamp(impactSpeed, 0f, 3f);
        waterSurface?.Splash(splashPosition.x, clampedForce);
    }

    private void SpawnSplash(Vector2 position)
    {
        if (splashParticlePrefab == null) return;
        Instantiate(splashParticlePrefab, position, Quaternion.identity);
    }

}
