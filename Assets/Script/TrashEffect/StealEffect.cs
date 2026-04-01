using UnityEngine;

[CreateAssetMenu(fileName = "StealEffect", menuName = "Game/Trash Effects/Steal")]
public class StealEffect : TrashEffect
{
    [Header("Steal Settings")]
    public bool stealHealth = true;
    public float stealAmount = 10f;
    public bool stealPercentage = false;
    [Range(0f, 1f)] public float stealPercent = 0.1f;

    public override void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        var playerHealth = targetObject.GetComponent<PlayerHealth>();
        if (playerHealth == null || playerHealth.IsDead) return;

        float stealValue = stealPercentage
            ? playerHealth.MaxHealth * stealPercent
            : stealAmount;

        // Steal dari player
        playerHealth.TakeDamage(stealValue, DeathCause.Drowning);

        // Visual feedback
        SpawnVFX(hitPoint != Vector3.zero ? hitPoint : targetObject.transform.position, Quaternion.identity);
        PlaySFX();

        // Optional: Heal source jika ada health system
        // (bisa ditambah jika sampah punya health)
    }
}