using System.Collections;
using UnityEngine;

public class BossPrototypeRocket : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float spriteRotationOffset = -90f;

    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 11f;
    [SerializeField] private float knockbackDuration = 0.22f;

    private BossPrototypeController ownerBoss;
    private Transform playerTarget;
    private Vector2 moveDirection;
    private float moveSpeed;
    private float damageToPlayer;
    private float damageToBoss;
    private float lifetime;
    private float startTime;
    private float aimLockDelay;
    private bool isMoving;
    private bool isReflected;

    public void Initialize(
        BossPrototypeController owner,
        Transform target,
        float lockDelay,
        float speed,
        float playerDamage,
        float reflectedBossDamage,
        float maxLifetime)
    {
        ownerBoss = owner;
        playerTarget = target;
        aimLockDelay = Mathf.Max(0f, lockDelay);
        moveSpeed = Mathf.Max(0.1f, speed);
        damageToPlayer = Mathf.Max(0f, playerDamage);
        damageToBoss = Mathf.Max(0f, reflectedBossDamage);
        lifetime = Mathf.Max(0.5f, maxLifetime);
        startTime = Time.time;

        StartCoroutine(BeginFlight());
    }

    private IEnumerator BeginFlight()
    {
        float elapsed = 0f;
        while (elapsed < aimLockDelay)
        {
            if (playerTarget != null)
                RotateTowards(playerTarget.position);

            elapsed += Time.deltaTime;
            yield return null;
        }

        Vector2 targetDirection;
        if (playerTarget != null)
        {
            targetDirection = ((Vector2)playerTarget.position - (Vector2)transform.position).normalized;
        }
        else
        {
            targetDirection = transform.right;
        }

        if (targetDirection.sqrMagnitude <= 0.0001f)
            targetDirection = Vector2.right;

        moveDirection = targetDirection.normalized;
        RotateTowards((Vector2)transform.position + moveDirection);
        isMoving = true;
    }

    private void Update()
    {
        if (Time.time - startTime >= lifetime)
        {
            DestroyRocket();
            return;
        }

        if (!isMoving)
            return;

        transform.position += (Vector3)(moveDirection * moveSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
            return;

        if (other.CompareTag("Border"))
        {
            Explode();
            return;
        }

        BossPrototypeController hitBoss = other.GetComponentInParent<BossPrototypeController>();
        if (hitBoss == null)
            hitBoss = other.GetComponent<BossPrototypeController>();

        if (hitBoss != null)
        {
            if (isReflected && hitBoss == ownerBoss)
            {
                hitBoss.TakeDamage(damageToBoss);
                Explode();
            }
            return;
        }

        PlayerDash dash = other.GetComponentInParent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            ReflectToBoss();
            return;
        }

        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damageToPlayer, DeathCause.EatenByEnemy);
            ApplyPlayerKnockback(playerHealth.transform);
            Explode();
        }
    }

    private void ReflectToBoss()
    {
        if (ownerBoss == null || ownerBoss.IsDead)
        {
            Explode();
            return;
        }

        Vector2 targetDirection = ((Vector2)ownerBoss.transform.position - (Vector2)transform.position).normalized;
        if (targetDirection.sqrMagnitude <= 0.0001f)
            targetDirection = -moveDirection;

        moveDirection = targetDirection.normalized;
        moveSpeed *= 1.5f;
        isReflected = true;
        isMoving = true;

        RotateTowards((Vector2)transform.position + moveDirection);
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

    private void RotateTowards(Vector2 worldTarget)
    {
        Vector2 direction = worldTarget - (Vector2)transform.position;
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + spriteRotationOffset);
    }

    private void Explode()
    {
        if (explosionPrefab != null)
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        DestroyRocket();
    }

    private void DestroyRocket()
    {
        Destroy(gameObject);
    }
}
