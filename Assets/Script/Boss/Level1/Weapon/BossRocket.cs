using UnityEngine;
using System.Collections;

public class BossRocket : MonoBehaviour
{
    [Header("Visual & Damage")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float damage = 100f;
    [Tooltip("Ubah ke -90 jika sprite asli roketmu menghadap ke Atas. Biarkan 0 jika menghadap Kanan.")]
    [SerializeField] private float spriteRotationOffset = -90f;

    private float speed;
    private Vector2 moveDirection;
    private bool isFired = false;
    private Vector3 startPosition;
    private float angleOffset = 0f;
    private BossHealth cachedBossHealth;

    private void Start()
    {
        cachedBossHealth = FindAnyObjectByType<BossHealth>();
    }

    public void Initialize(Transform playerTarget, float lockDelay, float rocketSpeed, float rocketDamage, float spreadAngle = 0f)
    {
        speed = rocketSpeed;
        damage = rocketDamage;
        startPosition = transform.position;
        angleOffset = spreadAngle; // Simpan sudut kemiringan

        StartCoroutine(RocketSequence(playerTarget, lockDelay));
    }

    private IEnumerator RocketSequence(Transform target, float lockDelay)
    {
        // --- FASE 1: MEMBIDIK (DENGAN FORMASI KIPAS) ---
        float elapsed = 0f;
        while (elapsed < lockDelay)
        {
            if (target != null)
            {
                Vector2 aimDir = (target.position - transform.position).normalized;
                float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;

                // Tambahkan angleOffset agar moncongnya langsung membentuk jari ayam!
                transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + angleOffset + spriteRotationOffset);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // --- FASE 2: KUNCI POSISI & TEMBAK ---
        if (target != null)
        {
            Vector2 baseDir = (target.position - transform.position).normalized;
            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

            // Hitung arah luncuran sesungguhnya (Sudut ke player + Sudut sebaran)
            float finalAngle = baseAngle + angleOffset;
            moveDirection = new Vector2(Mathf.Cos(finalAngle * Mathf.Deg2Rad), Mathf.Sin(finalAngle * Mathf.Deg2Rad));
        }
        else
        {
            moveDirection = Vector2.down;
        }

        float displayAngle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, displayAngle + spriteRotationOffset);

        isFired = true;
    }

    private void Update()
    {
        // Jika belum ditembakkan (masih delay), jangan bergerak
        if (!isFired) return;

        // Meluncur lurus searah dengan moveDirection tanpa memedulikan posisi player lagi
        transform.position += (Vector3)moveDirection * speed * Time.deltaTime;

        // Auto destroy jika sudah terbang terlalu jauh dari titik kemunculannya (misal 40 unit)
        if (Vector3.Distance(transform.position, startPosition) > 40f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Kena border/wall
        if (other.CompareTag("Border"))
            Explode();

        // CEK DASH DULU — prioritas lebih tinggi dari damage
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            ReflectToBoss();
            return; // tidak lanjut ke damage
        }

        // Kena player tapi tidak dash — kena damage
        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            ph.TakeDamage(damage, DeathCause.EatenByEnemy);
            Explode();
            return;
        }

    }

    private void ReflectToBoss()
    {
        BossHealth boss = cachedBossHealth;
        if (boss == null || boss.IsDead)
        {
            Explode();
            return;
        }

        moveDirection = (boss.transform.position -
                        transform.position).normalized;
        float angle = Mathf.Atan2(moveDirection.y,
                        moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f,
                             angle + spriteRotationOffset);
        speed *= 1.5f;
        isFired = true; // pastikan isFired true setelah reflect

        CameraShake.Instance?.Shake(0.15f, 0.1f);

        // Spawn efek partikel di posisi pantul (opsional)
        if (explosionPrefab != null)
        {
            GameObject effect = Instantiate(explosionPrefab,
                                transform.position,
                                Quaternion.identity);
            Destroy(effect, 0.5f);
        }
    }

    private void Explode()
    {
        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
