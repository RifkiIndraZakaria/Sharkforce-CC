using UnityEngine;

[CreateAssetMenu(fileName = "DamageEffect", menuName = "Game/Trash Effects/Damage")]
public class DamageEffect : TrashEffect
{
    [Header("Damage Settings")]
    public float damageAmount = 10f;
    public bool isPercentageDamage = false;
    [Range(0f, 1f)] public float healthPercentDamage = 0.1f;
    public bool ignoreInvincibility = false;
    public DeathCause deathCause = DeathCause.HitObstacle;
    public bool useInstaKill = false; // Untuk damage fatal

    public override void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        var playerHealth = targetObject.GetComponent<PlayerHealth>();
        if (playerHealth == null) return;

        // Spawn VFX di hit point atau di player
        SpawnVFX(hitPoint != Vector3.zero ? hitPoint : targetObject.transform.position, Quaternion.identity);
        PlaySFX();
        ShakeScreen();

        if (useInstaKill)
        {
            playerHealth.InstaKill();
            return;
        }

        float finalDamage = isPercentageDamage
            ? playerHealth.MaxHealth * healthPercentDamage
            : damageAmount;

        // Gunakan TakeDamage dengan DeathCause yang spesifik
        playerHealth.TakeDamage(finalDamage, deathCause);
    }
}