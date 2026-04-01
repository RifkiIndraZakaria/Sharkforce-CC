using UnityEngine;

[CreateAssetMenu(fileName = "KnockbackEffect", menuName = "Game/Trash Effects/Knockback")]
public class KnockbackEffect : TrashEffect
{
    [Header("Knockback Settings")]
    public float knockbackForce = 10f;
    public float upwardForce = 2f;
    public float stunDuration = 0.3f;
    public bool ignoreMass = false;
    public bool usePlayerKnockbackComponent = true; // Gunakan PlayerKnockback jika ada

    public override void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        // Coba gunakan PlayerKnockback component dulu (lebih reliable)
        if (usePlayerKnockbackComponent)
        {
            var playerKnockback = targetObject.GetComponent<PlayerKnockback>();
            if (playerKnockback != null)
            {
                Vector2 direction = CalculateDirection(targetObject, sourceObject, hitPoint);
                playerKnockback.ApplyKnockback(direction, knockbackForce, stunDuration);

                SpawnVFX(hitPoint != Vector3.zero ? hitPoint : targetObject.transform.position,
                    Quaternion.LookRotation(direction));
                PlaySFX();
                ShakeScreen();
                return;
            }
        }

        // Fallback: manual knockback
        var rb = targetObject.GetComponent<Rigidbody2D>();
        if (rb == null) return;

        Vector2 manualDirection = CalculateDirection(targetObject, sourceObject, hitPoint);
        float finalForce = ignoreMass ? knockbackForce : knockbackForce / rb.mass;

        rb.AddForce(manualDirection * finalForce, ForceMode2D.Impulse);

        // Manual stun
        var playerStun = targetObject.GetComponent<PlayerStun>();
        if (playerStun != null && stunDuration > 0f)
            playerStun.ApplyStun(stunDuration);

        SpawnVFX(hitPoint != Vector3.zero ? hitPoint : targetObject.transform.position,
            Quaternion.LookRotation(manualDirection));
        PlaySFX();
        ShakeScreen();
    }

    private Vector2 CalculateDirection(GameObject target, GameObject source, Vector3 hitPoint)
    {
        Vector2 direction;

        // Prioritaskan arah dari source ke target
        if (source != null)
        {
            direction = (target.transform.position - source.transform.position).normalized;
        }
        else if (hitPoint != Vector3.zero)
        {
            direction = (target.transform.position - hitPoint).normalized;
        }
        else
        {
            // Random direction jika tidak ada info
            direction = Random.insideUnitCircle.normalized;
        }

        // Tambah upward force
        direction.y += upwardForce / knockbackForce;
        direction.Normalize();

        return direction;
    }
}