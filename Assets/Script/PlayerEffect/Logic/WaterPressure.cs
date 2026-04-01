using UnityEngine;

public class WaterPressure : MonoBehaviour
{
    [Header("Kedalaman")]
    [SerializeField] private float safeDepth = -2f;  // Y mulai ada tekanan
    [SerializeField] private float maxDepth = -15f; // Y tekanan maksimal

    [Header("Drain Multiplier")]
    [SerializeField] private float minDrainMult = 1f;   // multiplier di permukaan
    [SerializeField] private float maxDrainMult = 4f;   // multiplier di kedalaman max

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerWaterPhysics waterPhysics;
    [SerializeField] private PressureGaugeUI pressureUI;

    public float PressurePercent { get; private set; }
    public float DrainMultiplier { get; private set; } = 1f;
    private PlayerReferenceBinder referenceBinder;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        ResolveReferences();
    }

    private void Update()
    {
        if (waterPhysics == null)
        {
            ResolveReferences();
            if (waterPhysics == null)
                return;
        }

        if (!waterPhysics.IsInWater)
        {
            PressurePercent = 0f;
            DrainMultiplier = minDrainMult;
            pressureUI?.UpdateGauge(0f);
            return;
        }

        float depth = transform.position.y;
        float t = Mathf.InverseLerp(safeDepth, maxDepth, depth);
        PressurePercent = Mathf.Clamp01(t);
        DrainMultiplier = Mathf.Lerp(minDrainMult, maxDrainMult,
                              PressurePercent);

        pressureUI?.UpdateGauge(PressurePercent);
    }

    public float GetDrainMultiplier() => DrainMultiplier;

    private void ResolveReferences()
    {
        if (referenceBinder == null)
            referenceBinder = GetComponent<PlayerReferenceBinder>();

        if (playerHealth == null)
            playerHealth = referenceBinder != null
                ? referenceBinder.PlayerHealth
                : GetComponent<PlayerHealth>();

        if (waterPhysics == null)
            waterPhysics = referenceBinder != null
                ? referenceBinder.PlayerWaterPhysics
                : GetComponent<PlayerWaterPhysics>();

        if (pressureUI == null)
            pressureUI = referenceBinder != null
                ? referenceBinder.PressureGaugeUI
                : FindFirstObjectByType<PressureGaugeUI>();
    }
}
