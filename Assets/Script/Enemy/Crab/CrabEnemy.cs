using UnityEngine;
using System.Collections;

public class CrabEnemy : MonoBehaviour, IDamageable
{
    // =============================================
    // State Machine
    // =============================================
    private enum CrabState
    {
        Emerging,
        Patrolling,
        ApproachingTrash, // State baru untuk mendekati sampah
        PreparingJump,
        Jumping,
        Retreating,
        Stunned,
        Dying,
        Dead
    }

    // =============================================
    // Inspector Fields
    // =============================================

    [Header("Data Musuh")]
    [SerializeField] private EnemyObjectData data;

    [Header("Sensors (Wajib Diisi)")]
    [SerializeField] private PlayerDetector playerDetector;
    [SerializeField] private TrashDetector trashDetector;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float patrolRange = 3f;
    [SerializeField] private float emergeSpeed = 2f;
    [SerializeField] private float emergeDistance = 1.2f;

    [Header("Jump Attack")]
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private float jumpHorizontalForce = 5f;
    [SerializeField] private float jumpCooldown = 3f;
    [SerializeField] private float prepareDuration = 0.6f;

    [Header("Retreat")]
    [SerializeField] private float retreatAfterSeconds = 8f;
    [SerializeField] private float retreatSpeed = 3f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color flashHitColor = Color.red;
    [SerializeField] private float flashDuration = 0.1f;

    [Header("Audio")]
    [SerializeField] private AudioClip sfxJump;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 14f;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckDistance = 0.3f;
    [SerializeField] private Transform groundCheckPoint;

    [Header("Flipped / Stunned State")]
    [SerializeField] private float flipRecoveryTime = 1.5f;
    [SerializeField] private float flipJumpForce = 5f;

    // =============================================
    // Private State
    // =============================================
    private CrabState currentState = CrabState.Emerging;
    private Rigidbody2D rb;

    private Vector2 spawnPosition;
    private Vector2 patrolOrigin;
    private bool movingRight = true;
    private float currentHealth;
    private bool isDead = false;

    private float jumpCooldownTimer = 0f;
    private float retreatTimer = 0f;
    private Color originalColor;
    private Collider2D[] cachedColliders;

    // =============================================
    // Unity Lifecycle
    // =============================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.centerOfMass = new Vector2(0f, -0.3f);
        cachedColliders = GetComponentsInChildren<Collider2D>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        originalColor = spriteRenderer.color;
    }

    private void Start()
    {
        // Validasi Sensor
        if (playerDetector == null) playerDetector = GetComponent<PlayerDetector>();
        if (trashDetector == null) trashDetector = GetComponent<TrashDetector>();

        spawnPosition = transform.position;

        if (data != null)
            currentHealth = data.maxHealth;
        else
            Debug.LogWarning($"[CrabEnemy] {gameObject.name}: EnemyObjectData belum di-assign!");

        if (data != null)
            GameManager.Instance?.Data.DiscoverEnemy(data.enemyId);

        StartCoroutine(EmergeRoutine());
    }

    private void Update()
    {
        if (isDead) return;

        if (jumpCooldownTimer > 0f)
            jumpCooldownTimer -= Time.deltaTime;

        if (currentState == CrabState.Patrolling ||
            currentState == CrabState.ApproachingTrash ||
            currentState == CrabState.PreparingJump)
        {
            float zRot = transform.eulerAngles.z;
            zRot = (zRot % 360 + 360) % 360;

            if (zRot > 60f && zRot < 300f)
                StartCoroutine(RecoverFromFlipRoutine());
        }

        switch (currentState)
        {
            case CrabState.Patrolling:
            case CrabState.ApproachingTrash:
                HandleAIBehavior();
                HandleRetreatTimer();
                break;

            case CrabState.Jumping:
                CheckLanding();
                break;
        }
    }

    // =============================================
    // State: AI Behavior (Patrol / Target Trash / Attack)
    // =============================================

    private void HandleAIBehavior()
    {
        // PRIORITAS 1: Cek Player
        if (jumpCooldownTimer <= 0f && playerDetector != null)
        {
            if (playerDetector.IsPlayerDetected(out Transform playerTransform))
            {
                StartCoroutine(PrepareAndJump(playerTransform));
                return; // Berhenti patroli, masuk ke state attack
            }
        }

        // PRIORITAS 2: Cek Sampah
        if (trashDetector != null)
        {
            Transform nearestTrash = trashDetector.GetNearestTrash();
            if (nearestTrash != null)
            {
                currentState = CrabState.ApproachingTrash;
                ApproachTarget(nearestTrash);
                return; // Sedang mengejar sampah, lompati patroli biasa
            }
        }

        // PRIORITAS 3: Patroli Biasa
        currentState = CrabState.Patrolling;
        HandlePatrol();
    }

    private void HandlePatrol()
    {
        float direction = movingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(direction * patrolSpeed, rb.linearVelocity.y);
        spriteRenderer.flipX = !movingRight;

        if (movingRight && transform.position.x >= patrolOrigin.x + patrolRange)
            movingRight = false;
        else if (!movingRight && transform.position.x <= patrolOrigin.x - patrolRange)
            movingRight = true;
    }

    private void ApproachTarget(Transform target)
    {
        // Tentukan arah berdasarkan posisi sampah
        float direction = Mathf.Sign(target.position.x - transform.position.x);

        movingRight = direction > 0;
        spriteRenderer.flipX = !movingRight;

        // Bergerak ke arah sampah
        rb.linearVelocity = new Vector2(direction * patrolSpeed, rb.linearVelocity.y);

        // Update titik asal patroli agar setelah makan sampah, ia patroli di area baru tersebut
        patrolOrigin = transform.position;
    }

    // =============================================
    // State: Emerge & Prepare Jump & Retreat
    // =============================================

    private IEnumerator EmergeRoutine()
    {
        currentState = CrabState.Emerging;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        Vector2 targetPos = spawnPosition + Vector2.up * emergeDistance;
        float elapsed = 0f;
        float duration = emergeDistance / emergeSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector2.Lerp(spawnPosition, targetPos, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        transform.position = targetPos;
        patrolOrigin = transform.position;
        rb.gravityScale = 3f;

        retreatTimer = retreatAfterSeconds;
        currentState = CrabState.Patrolling;
    }

    private IEnumerator PrepareAndJump(Transform targetTransform)
    {
        currentState = CrabState.PreparingJump;
        rb.linearVelocity = Vector2.zero;

        float elapsed = 0f;
        while (elapsed < prepareDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.PingPong(elapsed * 4f, 1f);
            transform.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.7f, t), 1f);
            yield return null;
        }
        transform.localScale = Vector3.one;

        if (targetTransform != null && !isDead)
        {
            Vector2 dirToTarget = ((Vector2)targetTransform.position - (Vector2)transform.position).normalized;
            Vector2 jumpVel = new Vector2(dirToTarget.x * jumpHorizontalForce, jumpForce);

            rb.linearVelocity = jumpVel;
            PlayConfiguredSfx(sfxJump);

            currentState = CrabState.Jumping;
            jumpCooldownTimer = jumpCooldown;
        }
        else
        {
            currentState = CrabState.Patrolling;
        }
    }

    private void HandleRetreatTimer()
    {
        retreatTimer -= Time.deltaTime;
        if (retreatTimer <= 0f)
            StartCoroutine(RetreatRoutine());
    }

    private IEnumerator RetreatRoutine()
    {
        currentState = CrabState.Retreating;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        transform.rotation = Quaternion.identity;

        Vector2 startPos = transform.position;
        float elapsed = 0f;
        float duration = Vector2.Distance(startPos, spawnPosition) / retreatSpeed;
        duration = Mathf.Max(duration, 0.1f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector2.Lerp(startPos, spawnPosition, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        transform.position = spawnPosition;
        rb.gravityScale = 3f;
        spriteRenderer.color = originalColor;
        StartCoroutine(EmergeRoutine());
    }

    // =============================================
    // Physics & Grounding
    // =============================================

    private void CheckLanding()
    {
        if (!IsGrounded()) return;

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        currentState = CrabState.Patrolling;
        retreatTimer = retreatAfterSeconds;
    }

    private IEnumerator RecoverFromFlipRoutine()
    {
        currentState = CrabState.Stunned;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        yield return new WaitForSeconds(flipRecoveryTime);

        rb.linearVelocity = new Vector2(0f, flipJumpForce);
        PlayConfiguredSfx(sfxJump);

        transform.rotation = Quaternion.identity;
        rb.angularVelocity = 0f;

        yield return new WaitForSeconds(0.1f);

        while (!IsGrounded()) yield return null;

        currentState = CrabState.Patrolling;
        retreatTimer = retreatAfterSeconds;
    }

    private bool IsGrounded()
    {
        Vector2 origin = groundCheckPoint != null ? (Vector2)groundCheckPoint.position : (Vector2)transform.position + Vector2.down * 0.4f;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, groundLayer);
        return hit.collider != null;
    }

    // =============================================
    // Damage & Death
    // =============================================

    public void TakeHit(float damage = 1f)
    {
        if (isDead) return;
        if (currentState == CrabState.Dead) return;

        currentHealth -= damage;

        if (data != null)
        {
            if (data.hitParticlePrefab != null)
                Instantiate(data.hitParticlePrefab, transform.position, Quaternion.identity);

            PlayConfiguredSfx(data.sfxHit);
        }

        StartCoroutine(FlashRoutine());

        if (currentHealth <= 0f) StartCoroutine(DieRoutine());
    }

    public void ReceiveHit(HitData hitData)
    {
        TakeHit(hitData.Damage);
    }

    private IEnumerator DieRoutine()
    {
        if (isDead) yield break;
        isDead = true;
        currentState = CrabState.Dead;
        DisableCombatAndPhysics();

        if (data != null)
        {
            if (data.deathParticlePrefab != null)
                Instantiate(data.deathParticlePrefab, transform.position, Quaternion.identity);

            PlayConfiguredSfx(data.sfxDeath);
            GameManager.Instance?.Data.AddScore(data.scoreValue);
            GameManager.Instance?.Data.DefeatEnemy(data.enemyId);
        }

        CameraShake.Instance?.Shake(0.2f, 0.1f);

        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        float duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, elapsed / duration);
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator FlashRoutine()
    {
        spriteRenderer.color = flashHitColor;
        yield return new WaitForSeconds(flashDuration);
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
    }

    // =============================================
    // Collision & Triggers
    // =============================================

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (isDead) return;

        // Jika menabrak sampah, hancurkan seketika (Crab "memakan/membersihkan" sampah)
        DestructibleObject trash = col.collider.GetComponentInParent<DestructibleObject>();
        if (trash == null)
            trash = col.gameObject.GetComponent<DestructibleObject>();
        if (trash != null)
        {
            trash.DestroyInstantly();
            return;
        }

        // Logic Damage Player
        PlayerDash dash = col.collider.GetComponentInParent<PlayerDash>();
        if (dash == null)
            dash = col.gameObject.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            Vector2 hitPoint = col.contactCount > 0
                ? col.GetContact(0).point
                : col.collider.ClosestPoint(transform.position);
            ReceiveHit(new HitData(
                dash.gameObject,
                gameObject,
                dash.DashDamage,
                hitPoint,
                ((Vector2)transform.position - (Vector2)dash.transform.position).normalized,
                HitSourceType.PlayerDash
            ));
            return;
        }

        PlayerHealth ph = col.collider.GetComponentInParent<PlayerHealth>();
        if (ph == null)
            ph = col.gameObject.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            if (ph.IsDead) return;

            float dmg = data != null ? data.damageToPlayer : 15f;
            float kbForce = data != null ? data.knockbackForce : 8f;
            float kbDur = data != null ? data.knockbackDuration : 0.4f;

            ph.TakeDamage(dmg, DeathCause.EatenByEnemy);

            PlayerKnockback knockback = col.gameObject.GetComponent<PlayerKnockback>();
            if (knockback != null)
            {
                Vector2 dir = (col.transform.position - transform.position).normalized;
                knockback.ApplyKnockback(dir, kbForce, kbDur);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;

        PlayerDash dash = other.GetComponentInParent<PlayerDash>();
        if (dash == null)
            dash = other.GetComponent<PlayerDash>();

        if (dash != null && dash.IsDashing)
        {
            ReceiveHit(new HitData(
                dash.gameObject,
                gameObject,
                dash.DashDamage,
                other.ClosestPoint(transform.position),
                ((Vector2)transform.position - (Vector2)dash.transform.position).normalized,
                HitSourceType.PlayerDash
            ));
            return;
        }

        if (IsBossAttack(other))
        {
            TakeHit(currentHealth);
        }
    }

    private bool IsBossAttack(Collider2D other)
    {
        return other.GetComponent<BossRocket>() != null ||
               other.GetComponentInParent<BossRocket>() != null ||
               other.GetComponent<ShockwaveDamage>() != null ||
               other.GetComponentInParent<ShockwaveDamage>() != null ||
               other.GetComponent<AnchorChainHitbox>() != null ||
               other.GetComponentInParent<AnchorChainHitbox>() != null ||
               other.GetComponent<BossBomb>() != null ||
               other.GetComponentInParent<BossBomb>() != null ||
               other.GetComponent<BossDrone>() != null ||
               other.GetComponentInParent<BossDrone>() != null;
    }

    private void DisableCombatAndPhysics()
    {
        if (playerDetector != null)
            playerDetector.enabled = false;

        if (trashDetector != null)
            trashDetector.enabled = false;

        if (cachedColliders != null)
        {
            foreach (var col in cachedColliders)
            {
                if (col != null)
                    col.enabled = false;
            }
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = 0f;
            rb.simulated = false;
        }
    }

    public void SetInitialDirection(bool moveRight)
    {
        movingRight = moveRight;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector2 origin = Application.isPlaying ? patrolOrigin : (Vector2)transform.position;
        Gizmos.DrawLine(origin + Vector2.left * patrolRange, origin + Vector2.right * patrolRange);

        Gizmos.color = Color.green;
        Vector2 checkOrigin = groundCheckPoint != null ? (Vector2)groundCheckPoint.position : (Vector2)transform.position + Vector2.down * 0.4f;
        Gizmos.DrawLine(checkOrigin, checkOrigin + Vector2.down * groundCheckDistance);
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
