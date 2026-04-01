using UnityEngine;

public class ShockwaveDamage : MonoBehaviour
{
    [SerializeField] private float damage = 100f;

    [Header("Stun Settings")]
    [SerializeField] private float stunDuration = 1.5f;

    private bool hasHitPlayer = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        DestructibleObject trash = other.GetComponent<DestructibleObject>();
        if (trash != null)
        {
            trash.DestroyInstantly();
            return;
        }

        if (hasHitPlayer) return;

        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph == null) return;

        // ── FIX BUG 2: Abaikan player yang sudah mati ──────────────
        // Tanpa pengecekan ini, ring shockwave yang masih mengembang
        // akan tetap men-trigger stun dan damage ke player yang mati,
        // sehingga PlayerStun.StunRoutine() mengembalikan movement.enabled
        // = true dan player bisa bergerak lagi setelah mati.
        if (ph.IsDead) return;

        // I-Frame: player tidak kena damage saat dash
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing) return;

        hasHitPlayer = true;

        // Terapkan stun
        PlayerStun stun = other.GetComponent<PlayerStun>();
        if (stun != null)
            stun.ApplyStun(stunDuration);

        // Terapkan damage
        ph.TakeDamage(damage, DeathCause.HitObstacle);
    }
}
