using UnityEngine;
using System.Collections;

public class BossExplosionEnemyDamage : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] private float damageRadius = 3f;
    [SerializeField] private float delay = 0.05f; // sedikit delay agar partikel jalan dulu

    private void Start()
    {
        StartCoroutine(DamageEnemiesDelayed());
    }

    private IEnumerator DamageEnemiesDelayed()
    {
        yield return new WaitForSeconds(delay);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, damageRadius);

        foreach (var hit in hits)
        {
            CrabEnemy crab = hit.GetComponent<CrabEnemy>();
            if (crab != null)
                crab.TakeHit(99); // instant kill
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, damageRadius);
    }
}
