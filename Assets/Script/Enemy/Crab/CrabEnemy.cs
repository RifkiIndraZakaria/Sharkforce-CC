using UnityEngine;
using System.Collections;

public class CrabEnemy : MonoBehaviour
{
    // =============================================
    // State Machine
    // =============================================
    private enum CrabState
    {
        Emerging,
        Patrolling,
        PreparingJump,
        Jumping,
        Stunned,
        Dying,
        Dead
    }

    // =============================================
    // Inspector Fields
    // =============================================

    [Header("Data Musuh")]
    [SerializeField] private EnemyObjectData data;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float patrolRange = 3f;
    [SerializeField] private float emergeSpeed = 2f;
    [SerializeField] private float emergeDistance = 1.2f;

    [Header("Jump Attack")]
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private float jumpHorizontalForce = 5f;
    [SerializeField] private float detectionRange = 6f;
    [SerializeField] private float jumpCooldown = 3f;
    [SerializeField] private float prepareDuration = 0.6f;

    // ── BUG 3 FIX: Field damageToPlayer, knockbackForce, knockbackDuration
    // dihapus dari sini. Nilainya sekarang dibaca dari EnemyObjectData
    // agar tidak ada dua sumber kebenaran yang bisa tidak sinkron.

    [Header("Retreat")]
    [SerializeField] private float retreatAfterSeconds = 8f;
    [SerializeField] private float retreatSpeed = 3f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color flashHitColor = Color.red;
    [SerializeField] private float flashDuration = 0.1f;

    // ── BUG 3 FIX: sfxHit, sfxDeath, hitParticlePrefab, deathParticlePrefab
    // dihapus dari sini, sekarang dibaca dari data.sfxHit, data.sfxDeath, dsb.

    [Header("Audio — sfxJump tidak ada di EnemyObjectData")]
    [SerializeField] private AudioClip sfxJump;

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
    private Transform playerTransform;

    private Vector2 spawnPosition;
    private Vector2 patrolOrigin;
    private bool movingRight = true;
    private float currentHealth;
    private bool isDead = false;

    private float jumpCooldownTimer = 0f;
    private float retreatTimer = 0f;
    private Color originalColor;

    // =============================================
    // Unity Lifecycle
    // =============================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.centerOfMass = new Vector2(0f, -0.3f);
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        originalColor = spriteRenderer.color;
    }

    private void Start()
    {
        spawnPosition = transform.position;

        if (data != null)
            currentHealth = data.maxHealth;
        else
            Debug.LogWarning($"[CrabEnemy] {gameObject.name}: " +
                             "EnemyObjectData belum di-assign di Inspector!");

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;

        // Catat musuh ini di archive saat pertama kali muncul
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
                HandlePatrol();
                HandleRetreatTimer();
                TryDetectPlayer();
                break;

            case CrabState.Jumping:
                CheckLanding();
                break;
        }
    }

    // =============================================
    // State: Emerge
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
            transform.position = Vector2.Lerp(spawnPosition, targetPos,
                                 Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        transform.position = targetPos;
        patrolOrigin = transform.position;
        rb.gravityScale = 3f;

        retreatTimer = retreatAfterSeconds;
        currentState = CrabState.Patrolling;
    }

    // =============================================
    // State: Patrol
    // =============================================

    private void HandlePatrol()
    {
        float direction = movingRight ? 1f : -1f;
        rb.linearVelocity = new Vector2(direction * patrolSpeed,
                            rb.linearVelocity.y);
        spriteRenderer.flipX = !movingRight;

        if (movingRight &&
            transform.position.x >= patrolOrigin.x + patrolRange)
            movingRight = false;
        else if (!movingRight &&
                 transform.position.x <= patrolOrigin.x - patrolRange)
            movingRight = true;
    }

    private void HandleRetreatTimer()
    {
        retreatTimer -= Time.deltaTime;
        if (retreatTimer <= 0f)
            StartCoroutine(RetreatRoutine());
    }

    private void TryDetectPlayer()
    {
        if (playerTransform == null) return;
        if (jumpCooldownTimer > 0f) return;

        float dist = Vector2.Distance(transform.position,
                     playerTransform.position);
        if (dist <= detectionRange)
            StartCoroutine(PrepareAndJump());
    }

    // =============================================
    // State: Prepare + Jump
    // =============================================

    private IEnumerator PrepareAndJump()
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

        if (playerTransform != null && !isDead)
        {
            Vector2 dirToPlayer = ((Vector2)playerTransform.position
                                  - (Vector2)transform.position).normalized;
            Vector2 jumpVel = new Vector2(
                dirToPlayer.x * jumpHorizontalForce, jumpForce);

            rb.linearVelocity = jumpVel;
            SoundManager.Instance?.PlaySFX(sfxJump);

            currentState = CrabState.Jumping;
            jumpCooldownTimer = jumpCooldown;
        }
        else
        {
            currentState = CrabState.Patrolling;
        }
    }

    // =============================================
    // State: Jumping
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
        SoundManager.Instance?.PlaySFX(sfxJump);

        transform.rotation = Quaternion.identity;
        rb.angularVelocity = 0f;

        yield return new WaitForSeconds(0.1f);

        while (!IsGrounded())
            yield return null;

        currentState = CrabState.Patrolling;
        retreatTimer = retreatAfterSeconds;
    }

    private bool IsGrounded()
    {
        Vector2 origin = groundCheckPoint != null
            ? (Vector2)groundCheckPoint.position
            : (Vector2)transform.position + Vector2.down * 0.4f;

        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down,
                           groundCheckDistance, groundLayer);
        return hit.collider != null;
    }

    // =============================================
    // State: Retreat
    // =============================================

    private IEnumerator RetreatRoutine()
    {
        currentState = CrabState.Dying;
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        Vector2 startPos = transform.position;
        float elapsed = 0f;
        float duration = Vector2.Distance(startPos, spawnPosition) / retreatSpeed;
        duration = Mathf.Max(duration, 0.1f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector2.Lerp(startPos, spawnPosition,
                                 Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        transform.position = spawnPosition;
        rb.gravityScale = 3f;
        StartCoroutine(EmergeRoutine());
    }

    // =============================================
    // Damage & Death
    // =============================================

    // ── BUG 2 FIX: Sebelumnya ada DUA method TakeHit ─────────────
    //
    //   TakeHit(int)   → dipanggil OnCollisionEnter2D, memanggil DieRoutine()
    //   TakeHit(float) → dipanggil OnTriggerEnter2D,  memanggil Die()
    //
    // Dua jalur berbeda menyebabkan:
    //   - DieRoutine() punya animasi mengecil + cek isDead
    //   - Die() langsung Destroy(0.1f) tanpa animasi, tanpa cek isDead
    //   - Keduanya tidak saling tahu → potensi double-destroy
    //
    // Diperbaiki: hanya ada SATU TakeHit(float) dan SATU DieRoutine().
    // ─────────────────────────────────────────────────────────────

    public void TakeHit(float damage = 1f)
    {
        if (isDead) return;
        if (currentState == CrabState.Dying ||
            currentState == CrabState.Dead) return;

        currentHealth -= damage;

        if (data != null)
        {
            if (data.hitParticlePrefab != null)
                Instantiate(data.hitParticlePrefab,
                            transform.position, Quaternion.identity);

            // ── BUG 1 FIX: data.sfxHit bukan data.hitSound ────────
            // Field di EnemyObjectData bernama sfxHit, bukan hitSound.
            SoundManager.Instance?.PlaySFX(data.sfxHit);
        }

        StartCoroutine(FlashRoutine());

        if (currentHealth <= 0f)
            StartCoroutine(DieRoutine());
    }

    private IEnumerator DieRoutine()
    {
        if (isDead) yield break;
        isDead = true;
        currentState = CrabState.Dead;

        if (data != null)
        {
            if (data.deathParticlePrefab != null)
                Instantiate(data.deathParticlePrefab,
                            transform.position, Quaternion.identity);

            // ── BUG 1 FIX: data.sfxDeath bukan data.deathSound ────
            SoundManager.Instance?.PlaySFX(data.sfxDeath);

            // Tambah skor
            GameManager.Instance?.Data.AddScore(data.scoreValue);

            // ── BUG 1 FIX: data.enemyId bukan data.enemyID ────────
            // EnemyObjectData pakai camelCase "enemyId" (d kecil).
            // Kode lama memakai "enemyID" (D kapital) → CS1061 error.
            GameManager.Instance?.Data.DefeatEnemy(data.enemyId);
        }

        CameraShake.Instance?.Shake(0.2f, 0.1f);

        // Animasi mengecil
        float elapsed = 0f;
        float duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(
                Vector3.one, Vector3.zero, elapsed / duration);
            yield return null;
        }

        Destroy(gameObject);
    }

    private IEnumerator FlashRoutine()
    {
        spriteRenderer.color = flashHitColor;
        yield return new WaitForSeconds(flashDuration);
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    // =============================================
    // Collision dengan Player
    // =============================================

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (isDead) return;

        PlayerDash dash = col.gameObject.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            TakeHit(currentHealth);
            return;
        }

        PlayerHealth ph = col.gameObject.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            if (ph.IsDead) return;

            // ── BUG 3 FIX: Baca dari data, bukan field lokal ───────
            // Sebelumnya damageToPlayer, knockbackForce, knockbackDuration
            // dibaca dari field SerializeField lokal di CrabEnemy,
            // sehingga nilai di EnemyObjectData tidak berpengaruh sama sekali.
            float dmg = data != null ? data.damageToPlayer : 15f;
            float kbForce = data != null ? data.knockbackForce : 8f;
            float kbDur = data != null ? data.knockbackDuration : 0.4f;

            ph.TakeDamage(dmg, DeathCause.EatenByEnemy);

            PlayerKnockback knockback =
                col.gameObject.GetComponent<PlayerKnockback>();
            if (knockback != null)
            {
                Vector2 dir = (col.transform.position
                              - transform.position).normalized;
                knockback.ApplyKnockback(dir, kbForce, kbDur);
            }
        }
    }

    // =============================================
    // Trigger (rocket, shockwave, anchor)
    // =============================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;

        if (other.GetComponent<BossRocket>() != null)
        { TakeHit(currentHealth); return; }

        if (other.GetComponent<ShockwaveDamage>() != null)
        { TakeHit(currentHealth); return; }

        if (other.GetComponent<AnchorChainHitbox>() != null)
        { TakeHit(currentHealth); return; }
    }

    // =============================================
    // Public API
    // =============================================

    public void SetInitialDirection(bool moveRight)
    {
        movingRight = moveRight;
    }

    // =============================================
    // Gizmos
    // =============================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector2 origin = Application.isPlaying
            ? patrolOrigin : (Vector2)transform.position;
        Gizmos.DrawLine(origin + Vector2.left * patrolRange,
                        origin + Vector2.right * patrolRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.green;
        Vector2 checkOrigin = groundCheckPoint != null
            ? (Vector2)groundCheckPoint.position
            : (Vector2)transform.position + Vector2.down * 0.4f;
        Gizmos.DrawLine(checkOrigin,
                        checkOrigin + Vector2.down * groundCheckDistance);
    }
}