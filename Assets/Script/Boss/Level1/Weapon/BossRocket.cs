using UnityEngine;
using System.Collections;

public class BossRocket : MonoBehaviour
{
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float damage = 15f;

    private Transform target;
    private float speed;
    private bool isTracking = false;

    public void Initialize(Transform playerTarget,
                           float lockDelay, float rocketSpeed,
                           float rocketDamage)
    {
        target = playerTarget;
        speed = rocketSpeed;
        damage = rocketDamage;
        StartCoroutine(RocketSequence(lockDelay));
    }

    private IEnumerator RocketSequence(float lockDelay)
    {
        // Diam sejenak — tandai posisi player
        yield return new WaitForSeconds(lockDelay);

        // Mulai kejar
        isTracking = true;
    }

    private void Update()
    {
        if (!isTracking || target == null) return;

        Vector2 dir = ((Vector2)target.position -
                            (Vector2)transform.position).normalized;
        transform.position += (Vector3)dir * speed * Time.deltaTime;

        // Rotasi menghadap arah gerak
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // Auto destroy setelah jauh
        if (Vector2.Distance(transform.position,
            target.position) > 30f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Kena player
        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            ph.TakeDamage(damage, DeathCause.EatenByEnemy);
            Explode();
            return;
        }

        // Di-dash player — pantulkan ke boss
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            ReflectToBoss();
            return;
        }

        // Kena dinding/lantai
        if (other.CompareTag("Wall") || other.CompareTag("Ground"))
            Explode();
    }

    private void ReflectToBoss()
    {
        isTracking = false;
        // Cari boss dan arahkan ke sana
        BossHealth boss = FindAnyObjectByType<BossHealth>();
        if (boss != null)
        {
            target = boss.transform;
            isTracking = true;
            speed *= 1.5f; // lebih cepat saat dipantulkan
        }
    }

    private void Explode()
    {
        if (explosionPrefab != null)
            Instantiate(explosionPrefab, transform.position,
                        Quaternion.identity);
        Destroy(gameObject);
    }
}