using UnityEngine;

public class TrashDetector : MonoBehaviour
{
    [Header("Settings")]
    public float detectionRadius = 5f;

    // Opsional: Untuk performa lebih baik, pastikan prefab sampah punya Layer khusus (misal: "Trash")
    [Tooltip("Layer khusus untuk objek sampah. Kosongkan (Nothing/Everything) jika ingin mengecek semua layer, namun disarankan pakai layer spesifik untuk performa.")]
    [SerializeField] private LayerMask trashLayer;

    /// <summary>
    /// Mencari objek sampah terdekat di dalam radius.
    /// </summary>
    public Transform GetNearestTrash()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, detectionRadius, trashLayer);

        Transform nearestTrash = null;
        float minDistance = float.MaxValue;

        foreach (Collider2D col in colliders)
        {
            // Pastikan objeknya benar-benar memiliki script DestructibleObject
            DestructibleObject trash = col.GetComponent<DestructibleObject>();
            if (trash != null)
            {
                float dist = Vector2.Distance(transform.position, col.transform.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearestTrash = col.transform;
                }
            }
        }

        return nearestTrash;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f); // Hijau transparan
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}