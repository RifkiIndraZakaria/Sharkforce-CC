using UnityEngine;

public class ShockwaveDamage : MonoBehaviour
{
    [SerializeField] private float damage = 100f;

    [Header("Stun Settings")]
    [SerializeField] private float stunDuration = 1.5f; // Durasi stun saat terkena shockwave

    private bool hasHitPlayer = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHitPlayer) return;

        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph == null) return;

        // Cek I-Frame — player tidak kena damage saat dash
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing) return;

        hasHitPlayer = true;

        // --- TERAPKAN STUN ---
        PlayerStun stun = other.GetComponent<PlayerStun>();
        if (stun != null)
        {
            stun.ApplyStun(stunDuration);
        }

        // Terapkan damage (Jika damage 100 membuat player langsung mati, 
        // kamu bisa menguranginya di Inspector agar efek stunnya bisa terlihat)
        ph.TakeDamage(damage, DeathCause.HitObstacle);
    }
}