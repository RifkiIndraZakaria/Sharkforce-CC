using UnityEngine;
using System.Collections;

public class BossRocket : MonoBehaviour
{
    [Header("Visual & Damage")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float damage = 100f;
    [Tooltip("Ubah ke -90 jika sprite asli roketmu menghadap ke Atas. Biarkan 0 jika menghadap Kanan.")]
    [SerializeField] private float spriteRotationOffset = -90f;

    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 11f;
    [SerializeField] private float knockbackDuration = 0.22f;

    [Header("Penetration Stats")]
    [Tooltip("Daya tembus roket menembus objek. Jika nabrak sampah HP 20, penetrate sisa 80. Jika habis, meledak.")]
    [SerializeField] private int penetrationPower = 100;

    [Header("Audio")]
    [SerializeField] private AudioClip sfxLaunch;
    [SerializeField] private AudioClip sfxExplode;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 18f;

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
        angleOffset = spreadAngle;

        StartCoroutine(RocketSequence(playerTarget, lockDelay));
    }

    private IEnumerator RocketSequence(Transform target, float lockDelay)
    {
        float elapsed = 0f;
        while (elapsed < lockDelay)
        {
            if (target != null)
            {
                Vector2 aimDir = (target.position - transform.position).normalized;
                float baseAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + angleOffset + spriteRotationOffset);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (target != null)
        {
            Vector2 baseDir = (target.position - transform.position).normalized;
            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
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

        PlayConfiguredSfx(sfxLaunch);
    }

    private void Update()
    {
        if (!isFired) return;

        transform.position += (Vector3)moveDirection * speed * Time.deltaTime;

        if (Vector3.Distance(transform.position, startPosition) > 40f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Border"))
        {
            Explode();
            return;
        }

        DestructibleObject trash = other.GetComponent<DestructibleObject>();
        if (trash != null)
        {
            int trashHP = trash.CurrentHealth;

            // Jika collider sampah tertabrak tapi HP-nya sudah 0 (sedang proses hancur), abaikan
            if (trashHP <= 0) return;

            // Hitung damage. Roket hanya bisa memberikan damage sebesar sisa daya tembusnya
            int damageToDeal = Mathf.Min(penetrationPower, trashHP);

            // Terapkan damage ke sampah
            trash.TakeHit(damageToDeal);

            // Kurangi daya tembus roket
            penetrationPower -= damageToDeal;

            // Jika daya tembus habis (atau kurang dari 0), roket hancur
            if (penetrationPower <= 0)
            {
                Explode();
            }
            return; // Return agar tidak lanjut ke logika player di frame ini
        }

        // CEK DASH DULU — prioritas lebih tinggi dari damage
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            ReflectToBoss();
            return;
        }

        // Kena player tapi tidak dash — kena damage
        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            ph.TakeDamage(damage, DeathCause.EatenByEnemy);
            ApplyPlayerKnockback(other.transform);
            Explode();
            return;
        }
    }

    private void ApplyPlayerKnockback(Transform playerTransform)
    {
        if (playerTransform == null)
            return;

        PlayerKnockback knockback = playerTransform.GetComponent<PlayerKnockback>();
        if (knockback == null)
            return;

        Vector2 knockbackDirection = moveDirection.sqrMagnitude > 0.0001f
            ? moveDirection.normalized
            : ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;

        knockback.ApplyKnockback(knockbackDirection, knockbackForce, knockbackDuration);
    }

    private void ReflectToBoss()
    {
        BossHealth boss = cachedBossHealth;
        if (boss == null || boss.IsDead)
        {
            Explode();
            return;
        }

        moveDirection = (boss.transform.position - transform.position).normalized;
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + spriteRotationOffset);

        speed *= 1.5f;

        // Pilihan bagus: Refresh daya tembus (Penetration) roket saat dipantulkan player!
        penetrationPower = 100;

        isFired = true;

        CameraShake.Instance?.Shake(0.15f, 0.1f);

        if (explosionPrefab != null)
        {
            GameObject effect = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(effect, 0.5f);
        }
    }

    private void Explode()
    {
        PlayConfiguredSfx(sfxExplode);

        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 3f);
        foreach (var hit in hits)
        {
            SeaweedWave rumput = hit.GetComponent<SeaweedWave>();
            if (rumput != null)
            {
                float arah = (hit.transform.position.x > transform.position.x) ? 7f : -7f;
                rumput.HitByShockwave(arah);
            }
        }

        Destroy(gameObject);
    }

    private void PlayConfiguredSfx(AudioClip clip, Vector3? worldPosition = null)
    {
        if (clip == null || SoundManager.Instance == null)
            return;

        if (!useDistanceBasedSfx)
        {
            SoundManager.Instance.PlaySFX(clip);
            return;
        }

        SoundManager.Instance.PlayWorldSFX(
            clip,
            worldPosition ?? transform.position,
            1f,
            sfxMinDistance,
            sfxMaxDistance);
    }
}
