using UnityEngine;

public class AnchorDamage : MonoBehaviour
{
    [SerializeField] private float damage = 30f;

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
    }
}
