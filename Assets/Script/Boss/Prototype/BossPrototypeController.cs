using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class BossPrototypeController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform rocketSpawnPoint;
    [SerializeField] private BossPrototypeRocket rocketPrefab;
    [SerializeField] private bool autoFindPlayer = true;
    [SerializeField] private bool autoStartAttack = false;

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth = 100f;

    [Header("Attack")]
    [SerializeField] private float firstAttackDelay = 1.5f;
    [SerializeField] private float attackInterval = 3f;
    [SerializeField] private float rocketLockDelay = 0.6f;
    [SerializeField] private float rocketSpeed = 8f;
    [SerializeField] private float rocketDamageToPlayer = 15f;
    [SerializeField] private float rocketDamageToBoss = 20f;
    [SerializeField] private float rocketLifetime = 6f;

    [Header("Events")]
    public UnityEvent onDeath;
    public UnityEvent<float> onHealthChanged;

    private Coroutine attackLoopCoroutine;
    private bool isDead;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f;
    public bool IsDead => isDead;

    private void Awake()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        if (currentHealth <= 0f)
            currentHealth = maxHealth;
    }

    private void Start()
    {
        TryFindPlayer();
        NotifyHealthChanged();

        if (autoStartAttack)
            StartAttackLoop();
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        firstAttackDelay = Mathf.Max(0f, firstAttackDelay);
        attackInterval = Mathf.Max(0.1f, attackInterval);
        rocketLockDelay = Mathf.Max(0f, rocketLockDelay);
        rocketSpeed = Mathf.Max(0.1f, rocketSpeed);
        rocketDamageToPlayer = Mathf.Max(0f, rocketDamageToPlayer);
        rocketDamageToBoss = Mathf.Max(0f, rocketDamageToBoss);
        rocketLifetime = Mathf.Max(0.5f, rocketLifetime);
    }

    public void StartAttackLoop()
    {
        if (isDead || rocketPrefab == null || rocketSpawnPoint == null)
            return;

        if (attackLoopCoroutine != null)
            StopCoroutine(attackLoopCoroutine);

        attackLoopCoroutine = StartCoroutine(AttackLoop());
    }

    public void StopAttackLoop()
    {
        if (attackLoopCoroutine == null)
            return;

        StopCoroutine(attackLoopCoroutine);
        attackLoopCoroutine = null;
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
        NotifyHealthChanged();

        if (currentHealth <= 0f)
            Die();
    }

    public void HealFull()
    {
        isDead = false;
        currentHealth = maxHealth;
        NotifyHealthChanged();
    }

    private IEnumerator AttackLoop()
    {
        if (firstAttackDelay > 0f)
            yield return new WaitForSeconds(firstAttackDelay);

        while (!isDead)
        {
            if (playerTransform == null)
                TryFindPlayer();

            if (playerTransform != null)
                FireRocket();

            yield return new WaitForSeconds(attackInterval);
        }
    }

    private void FireRocket()
    {
        BossPrototypeRocket rocket = Instantiate(
            rocketPrefab,
            rocketSpawnPoint.position,
            rocketSpawnPoint.rotation);

        rocket.Initialize(
            this,
            playerTransform,
            rocketLockDelay,
            rocketSpeed,
            rocketDamageToPlayer,
            rocketDamageToBoss,
            rocketLifetime);
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        StopAttackLoop();
        onDeath?.Invoke();
    }

    private void NotifyHealthChanged()
    {
        onHealthChanged?.Invoke(HealthPercent);
    }

    private void TryFindPlayer()
    {
        if (!autoFindPlayer || playerTransform != null)
            return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerTransform = player.transform;
    }

    private void OnDrawGizmosSelected()
    {
        if (rocketSpawnPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(rocketSpawnPoint.position, 0.2f);
        Gizmos.DrawLine(rocketSpawnPoint.position, rocketSpawnPoint.position + rocketSpawnPoint.right * 1.5f);
    }
}
