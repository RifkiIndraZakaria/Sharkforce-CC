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

    private void Awake()
    {
        playerDash = GetComponent<PlayerDash>();
        playerFollowMouse = GetComponent<PlayerFollowMouse>();
        playerHealth = GetComponent<PlayerHealth>();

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

        playerDash?.ApplyAttackUpgrade(progress.attackUpgradeLevel, dashDamagePerLevel);
        playerFollowMouse?.ApplySpeedUpgrade(progress.speedUpgradeLevel, speedPerLevel);
        playerHealth?.ApplyDurabilityUpgrade(progress.durabilityUpgradeLevel, healthPerLevel);
    }
}
