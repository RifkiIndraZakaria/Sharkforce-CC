using UnityEngine;

public class PlayerUpgradeApplier : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private MapData mapData;

    [Header("Attack Upgrade")]
    [SerializeField] private int dashDamagePerLevel = 1;

    [Header("Speed Upgrade")]
    [SerializeField] private float speedPerLevel = 0.75f;

    [Header("Durability Upgrade")]
    [SerializeField] private float healthPerLevel = 20f;

    private PlayerDash playerDash;
    private PlayerFollowMouse playerFollowMouse;
    private PlayerHealth playerHealth;
    private PlayerReferenceBinder referenceBinder;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        playerDash = referenceBinder != null ? referenceBinder.PlayerDash : GetComponent<PlayerDash>();
        playerFollowMouse = referenceBinder != null ? referenceBinder.PlayerFollowMouse : GetComponent<PlayerFollowMouse>();
        playerHealth = referenceBinder != null ? referenceBinder.PlayerHealth : GetComponent<PlayerHealth>();
        ResolveReferences();

        ApplyUpgrades();
    }

    private void ApplyUpgrades()
    {
        if (mapData == null || mapData.progressData == null)
        {
            Debug.LogWarning("[PlayerUpgradeApplier] MapData atau progressData belum di-assign.", this);
            return;
        }

        SaveSystem.LoadProgress(mapData.progressData);
        MapProgressData progress = mapData.progressData;

        Debug.Log(
            $"[PlayerUpgradeApplier] Applying upgrades | attackLevel={progress.attackUpgradeLevel}, attackPerLevel={dashDamagePerLevel}, currentAttackBefore={playerDash?.DashDamage.ToString() ?? "null"} | speedLevel={progress.speedUpgradeLevel}, speedPerLevel={speedPerLevel:F2}, currentSpeedBefore={playerFollowMouse?.maxSpeed.ToString("F2") ?? "null"}",
            this
        );

        playerDash?.ApplyAttackUpgrade(progress.attackUpgradeLevel, dashDamagePerLevel);
        playerFollowMouse?.ApplySpeedUpgrade(progress.speedUpgradeLevel, speedPerLevel);
        playerHealth?.ApplyDurabilityUpgrade(progress.durabilityUpgradeLevel, healthPerLevel);

        //Debug.Log(
        //    $"[PlayerUpgradeApplier] Finished upgrades | finalAttack={playerDash?.DashDamage.ToString() ?? "null"} | finalSpeed={playerFollowMouse?.maxSpeed.ToString("F2") ?? "null"} | finalHealth={playerHealth?.MaxHealth.ToString("F0") ?? "null"}",
        //    this
        //);
    }

    private void ResolveReferences()
    {
        if (mapData == null)
            mapData = referenceBinder != null
                ? referenceBinder.MapManager?.Data
                : FindFirstObjectByType<MapManager>()?.Data;
    }
}
