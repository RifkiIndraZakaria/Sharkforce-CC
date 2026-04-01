using UnityEngine;

public class PlayerDetector : MonoBehaviour
{
    [Header("Settings")]
    public float detectionRadius = 6f;

    // Menyimpan referensi ke script PlayerHealth milik player
    private PlayerHealth playerHealth;

    private void Start()
    {
        // Mencari objek di scene yang memiliki komponen PlayerHealth
        // Dilakukan satu kali saja saat musuh spawn agar performa tetap ringan
        playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (playerHealth == null)
        {
            Debug.LogWarning($"[PlayerDetector] PlayerHealth tidak ditemukan di scene oleh {gameObject.name}!");
        }
    }

    /// <summary>
    /// Mengembalikan true jika player masuk ke dalam radius DAN masih hidup.
    /// </summary>
    public bool IsPlayerDetected(out Transform targetTransform)
    {
        targetTransform = null;

        // Jika player tidak ditemukan ATAU player sudah mati, musuh tidak akan mendeteksi
        if (playerHealth == null || playerHealth.IsDead)
        {
            return false;
        }

        // Hitung jarak antara musuh ini dengan player
        float distance = Vector2.Distance(transform.position, playerHealth.transform.position);

        if (distance <= detectionRadius)
        {
            targetTransform = playerHealth.transform;
            return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}