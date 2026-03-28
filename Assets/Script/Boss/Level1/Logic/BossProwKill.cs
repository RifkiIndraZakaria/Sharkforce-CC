using UnityEngine;

public class BossProwKill : MonoBehaviour
{
    [Tooltip("Masukkan script BossMovement dari kapal utama ke sini")]
    [SerializeField] private BossMovement bossMovement;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 1. CEK PERGERAKAN: Jika kapal sedang diam (jeda patroli), batalkan serangan!
        if (bossMovement != null && !bossMovement.IsMoving)
        {
            return;
        }

        // 2. Jika kapal SEDANG BERGERAK, eksekusi player
        if (other.CompareTag("Player"))
        {
            PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();

            if (playerHealth != null)
            {
                playerHealth.InstaKill();
            }
        }
    }
}