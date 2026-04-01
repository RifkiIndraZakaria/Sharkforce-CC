using UnityEngine;

public class TrashDetector : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float detectionRangeX = 5f;
    [SerializeField] private float detectionHeight = 3f;

    // Opsional: Untuk performa lebih baik, pastikan prefab sampah punya Layer khusus (misal: "Trash")
    [Tooltip("Layer khusus untuk objek sampah. Kosongkan (Nothing/Everything) jika ingin mengecek semua layer, namun disarankan pakai layer spesifik untuk performa.")]
    [SerializeField] private LayerMask trashLayer;

    /// <summary>
    /// Mencari objek sampah terdekat di dalam area box berbasis range X.
    /// </summary>
    public Transform GetNearestTrash()
    {
        Vector2 boxSize = new Vector2(detectionRangeX * 2f, detectionHeight);
        Collider2D[] colliders = Physics2D.OverlapBoxAll(transform.position, boxSize, 0f, trashLayer);

        Transform nearestTrash = null;
        float minDistance = float.MaxValue;

        foreach (Collider2D col in colliders)
        {
            // Pastikan objeknya benar-benar memiliki script DestructibleObject
            DestructibleObject trash = col.GetComponentInParent<DestructibleObject>();
            if (trash == null)
                trash = col.GetComponent<DestructibleObject>();

            if (trash != null)
            {
                float distanceX = Mathf.Abs(transform.position.x - trash.transform.position.x);
                if (distanceX < minDistance)
                {
                    minDistance = distanceX;
                    nearestTrash = trash.transform;
                }
            }
        }

        return nearestTrash;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f); // Hijau transparan
        Gizmos.DrawWireCube(transform.position, new Vector3(detectionRangeX * 2f, detectionHeight, 0f));
    }
}
