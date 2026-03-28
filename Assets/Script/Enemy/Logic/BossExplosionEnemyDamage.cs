using UnityEngine;
using System.Collections;

public class BossExplosionEnemyDamage : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] private float damageRadius = 3f;
    [SerializeField] private float delay = 0.05f; // sedikit delay agar partikel jalan dulu

    [Header("Layer Filter")]
    [Tooltip("Set ke layer 'Enemy' agar OverlapCircleAll tidak memeriksa SEMUA collider di scene. " +
             "Jika dibiarkan kosong (Nothing), semua layer akan dicek.")]
    [SerializeField] private LayerMask enemyLayerMask = ~0; // default: semua layer

    private void Start()
    {
        StartCoroutine(DamageEnemiesDelayed());
    }

    private IEnumerator DamageEnemiesDelayed()
    {
        yield return new WaitForSeconds(delay);

        // Gunakan layerMask agar physics query lebih efisien —
        // hanya memeriksa collider pada layer musuh, bukan semua objek di scene.
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, damageRadius, enemyLayerMask);

        foreach (var hit in hits)
        {
            // Null-check defensif — meski jarang, collider bisa
            // ter-destroy di antara query dan iterasi.
            if (hit == null) continue;

            CrabEnemy crab = hit.GetComponent<CrabEnemy>();

            // TakeHit() sudah memiliki guard isDead secara internal,
            // tetapi cek activeInHierarchy mencegah memanggil method
            // pada objek yang sedang dalam proses Destroy().
            if (crab != null && crab.gameObject.activeInHierarchy)
                crab.TakeHit(99); // instant kill
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, damageRadius);
    }
}
