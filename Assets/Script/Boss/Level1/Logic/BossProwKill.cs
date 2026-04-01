using UnityEngine;

/// <summary>
/// Dipasang pada trigger collider di bagian depan (prow/haluan) kapal boss.
/// Membunuh player seketika ketika kapal sedang bergerak dan menabraknya.
///
/// Setup di Inspector:
///   • Pasang script ini pada child GameObject yang memiliki Trigger Collider2D
///     di bagian depan kapal (misal "ProwHitbox").
///   • Drag BossMovement kapal utama ke field bossMovement.
/// </summary>
public class BossProwKill : MonoBehaviour
{
    [Tooltip("Masukkan script BossMovement dari kapal utama ke sini.")]
    [SerializeField] private BossMovement bossMovement;

    //[Tooltip("Kecepatan minimum boss agar prow kill aktif. " +
    //         "Nilai kecil (misal 0.1) mencegah kill saat boss baru berhenti namun " +
    //         "IsMoving masih bernilai true karena lag satu frame.")]
    ////[SerializeField] private float minSpeedToKill = 0.5f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Hanya proses tag "Player"
        if (!other.CompareTag("Player")) return;

        PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();

        // Guard null dan sudah mati — mencegah double-kill jika trigger
        // menyentuh player di frame yang sama dengan kematian dari sumber lain.
        if (playerHealth == null || playerHealth.IsDead) return;

        // CEK PERGERAKAN: Jika kapal sedang diam (jeda patroli), tidak ada efek.
        // Ini mencegah player mati hanya karena berdiam di bawah haluan kapal.
        if (bossMovement != null && !bossMovement.IsMoving) return;

        // Kapal SEDANG BERGERAK → eksekusi player
        playerHealth.InstaKill();
    }
}
