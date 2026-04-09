using UnityEngine;

public class AnchorDamage : MonoBehaviour
{
    [SerializeField] private float damage = 30f;
    [SerializeField] private float knockbackForce = 13f;
    [SerializeField] private float knockbackDuration = 0.35f;
    [SerializeField] private float upwardKnockbackBias = 0.3f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        DestructibleObject trash = other.GetComponent<DestructibleObject>();
        if (trash != null)
        {
            trash.DestroyInstantly();
            return;
        }

        // Cek apakah yang tertabrak adalah player
        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph == null) return;

        // Jangan damage player yang sudah mati — mencegah
        // animasi mati terganggu oleh damage susulan dari jangkar.
        if (ph.IsDead) return;

        // I-Frame — player tidak kena damage jika sedang dash menembus jangkar
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing) return;

        ph.TakeDamage(damage, DeathCause.HitObstacle);
        ApplyPlayerKnockback(other.transform);
    }

    private void ApplyPlayerKnockback(Transform playerTransform)
    {
        if (playerTransform == null)
            return;

        PlayerKnockback knockback = playerTransform.GetComponent<PlayerKnockback>();
        if (knockback == null)
            return;

        Vector2 knockbackDirection = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
        if (knockbackDirection.sqrMagnitude <= 0.0001f)
            knockbackDirection = Vector2.up;

        knockbackDirection.y += upwardKnockbackBias;
        knockback.ApplyKnockback(knockbackDirection.normalized, knockbackForce, knockbackDuration);
    }
}
