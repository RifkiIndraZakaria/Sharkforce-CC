using UnityEngine;

public class ShockwaveDamage : MonoBehaviour
{
    [SerializeField] private float damage = 100f;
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
        ph.TakeDamage(damage, DeathCause.HitObstacle);
    }
}