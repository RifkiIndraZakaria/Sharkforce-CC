using UnityEngine;
using System.Collections;

public class CrabEnemy : MonoBehaviour
{
    // =============================================
    // State Machine
    // =============================================
    private enum CrabState
    {
        Emerging,       // Keluar dari pipa (animasi muncul)
        Patrolling,     // Jalan kiri-kanan di atas pipa
        PreparingJump,  // Berdiam sejenak sebelum melompat
        Jumping,        // Sedang melompat ke arah player
        Stunned,        // Setelah mendarat, kembali ke normal
        Dying,          // Sedang mati (animasi death)
        Dead            // Sudah mati
    }

    // =============================================
    // Inspector Fields
    // =============================================

    [Header("Data Musuh")]
    [SerializeField] private EnemyObjectData data;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float patrolRange = 3f;        // jarak patroli kiri-kanan dari spawn
    [SerializeField] private float emergeSpeed = 2f;        // kecepatan keluar dari pipa
    [SerializeField] private float emergeDistance = 1.2f;   // seberapa jauh keluar dari pipa

    [Header("Jump Attack")]
    [SerializeField] private float jumpForce = 10f;         // kekuatan lompatan
    [SerializeField] private float jumpHorizontalForce = 5f;// komponen horizontal
    [SerializeField] private float detectionRange = 6f;     // jarak deteksi player
    [SerializeField] private float jumpCooldown = 3f;       // jeda antar lompatan
    [SerializeField] private float prepareDuration = 0.6f;  // durasi animasi ancang-ancang

    [Header("Damage & Knockback ke Player")]
    [SerializeField] private float damageToPlayer = 15f;
    [SerializeField] private float knockbackForce = 8f;
    [SerializeField] private float knockbackDuration = 0.4f;


    [Header("Retreat (kembali ke pipa)")]
    [SerializeField] private float retreatAfterSeconds = 8f;  // waktu sebelum kembali ke pipa
    [SerializeField] private float retreatSpeed = 3f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color flashHitColor = Color.red;
    [SerializeField] private float flashDuration = 0.1f;

    [Header("Particles & Sound")]
    [SerializeField] private GameObject hitParticlePrefab;
    [SerializeField] private GameObject deathParticlePrefab;
    [SerializeField] private AudioClip sfxHit;
    [SerializeField] private AudioClip sfxDeath;
    [SerializeField] private AudioClip sfxJump;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayer;         // layer "Ground"
    [SerializeField] private float groundCheckDistance = 0.3f;
    [SerializeField] private Transform groundCheckPoint;    // titik di bawah kepiting

    [Header("Flipped / Stunned State")]
    [SerializeField] private float flipRecoveryTime = 1.5f; // Lama kepiting meronta saat terbalik
    [SerializeField] private float flipJumpForce = 5f;      // Kekuatan lompatan untuk membalikkan badan

    // =============================================
    // Private State
    // =============================================
    private CrabState currentState = CrabState.Emerging;
    private Rigidbody2D rb;
    private Transform playerTransform;

    private Vector2 spawnPosition;     // posisi awal (mulut pipa)
    private Vector2 patrolOrigin;      // pusat patroli (setelah emerge)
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

        if (data != null) currentHealth = data.maxHealth;

        // Cari player otomatis
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            playerTransform = playerObj.transform;

        StartCoroutine(EmergeRoutine());
    }

    private void Update()
    {
        if (isDead) return;

        // Hitung cooldown lompatan
        if (jumpCooldownTimer > 0f)
            jumpCooldownTimer -= Time.deltaTime;

        // --- SENSOR KESEIMBANGAN MULAI DI SINI ---
        // Hanya cek keseimbangan jika sedang patroli atau siap melompat
        if (currentState == CrabState.Patrolling || currentState == CrabState.PreparingJump)
        {
            // Ambil nilai rotasi Z saat ini
            float zRot = transform.eulerAngles.z;

            // Normalisasi sudut agar selalu berada di kisaran 0-360 derajat
            zRot = (zRot % 360 + 360) % 360;

            // Jika miring lebih dari 60 derajat atau kurang dari 300 derajat (terbalik/terguling)
            if (zRot > 60f && zRot < 300f)
            {
                StartCoroutine(RecoverFromFlipRoutine());
            }
        }
        // --- SENSOR KESEIMBANGAN SELESAI ---

        switch (currentState)
        {
            case CrabState.Patrolling:
                HandlePatrol();
                HandleRetreatTimer();
                TryDetectPlayer();
                break;

            case CrabState.Jumping:
                // Cek apakah sudah mendarat kembali
                CheckLanding();
                break;

                // (State Stunned ditangani oleh Coroutine RecoverFromFlipRoutine)
        }
    }

    // =============================================
    // State: Emerge (Keluar dari pipa)
    // =============================================

    private IEnumerator EmergeRoutine()
    {
        currentState = CrabState.Emerging;

        // Nonaktifkan gravity saat emerge supaya tidak jatuh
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

        // Aktifkan gravity setelah keluar pipa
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
        rb.linearVelocity = new Vector2(direction * patrolSpeed, rb.linearVelocity.y);

        // Flip sprite
        spriteRenderer.flipX = !movingRight;

        // Logika pembalikan arah yang jauh lebih aman dan anti-bablas
        if (movingRight && transform.position.x >= patrolOrigin.x + patrolRange)
        {
            movingRight = false;
        }
        else if (!movingRight && transform.position.x <= patrolOrigin.x - patrolRange)
        {
            movingRight = true;
        }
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

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (dist <= detectionRange)
            StartCoroutine(PrepareAndJump());
    }

    // =============================================
    // State: Prepare + Jump
    // =============================================

    private IEnumerator PrepareAndJump()
    {
        currentState = CrabState.PreparingJump;
        rb.linearVelocity = Vector2.zero; // berhenti patroli

        // Animasi ancang-ancang: sedikit merunduk (scale Y mengecil)
        float elapsed = 0f;
        while (elapsed < prepareDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.PingPong(elapsed * 4f, 1f);
            transform.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.7f, t), 1f);
            yield return null;
        }
        transform.localScale = Vector3.one;

        // Lompat ke arah player
        if (playerTransform != null && !isDead)
        {
            Vector2 dirToPlayer = ((Vector2)playerTransform.position
                                  - (Vector2)transform.position).normalized;

            // Hitung velocity lompat: gabungkan arah ke player dengan gaya ke atas
            Vector2 jumpVel = new Vector2(
                dirToPlayer.x * jumpHorizontalForce,
                jumpForce
            );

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
    // State: Jumping - Cek mendarat
    // =============================================

    private void CheckLanding()
    {
        if (!IsGrounded()) return;

        // Sudah mendarat kembali
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        currentState = CrabState.Patrolling;
        retreatTimer = retreatAfterSeconds; // reset timer retreat setelah lompat
    }

    private IEnumerator RecoverFromFlipRoutine()
    {
        // 1. Ubah state agar kepiting berhenti berpatroli/menyerang
        currentState = CrabState.Stunned;

        // 2. Hentikan gerakan geser horizontal agar tidak meluncur terus
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        // 3. Tunggu sejenak (kepiting seolah sedang pusing/meronta)
        yield return new WaitForSeconds(flipRecoveryTime);

        // 4. Lakukan lompatan kecil ke atas untuk bangkit
        rb.linearVelocity = new Vector2(0f, flipJumpForce);
        SoundManager.Instance?.PlaySFX(sfxJump); // Opsional: mainkan suara lompat

        // 5. Putar paksa rotasinya kembali ke 0 (berdiri tegak)
        transform.rotation = Quaternion.identity;

        // 6. Matikan gaya putar sisa agar tidak terguling lagi di udara
        rb.angularVelocity = 0f;

        // 7. Beri jeda sangat singkat agar tubuhnya sempat lepas dari tanah
        yield return new WaitForSeconds(0.1f);

        // 8. Tunggu di udara sampai tubuhnya menginjak tanah lagi
        while (!IsGrounded())
        {
            yield return null;
        }

        // 9. Setelah mendarat dengan selamat, kembali rutinitas awal
        currentState = CrabState.Patrolling;
        retreatTimer = retreatAfterSeconds; // Reset timer pulang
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
    // State: Retreat (kembali ke pipa)
    // =============================================

    private IEnumerator RetreatRoutine()
    {
        currentState = CrabState.Dying; // gunakan Dying state agar tidak di-interrupt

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

        // Kembali dan muncul lagi
        transform.position = spawnPosition;
        rb.gravityScale = 3f;
        StartCoroutine(EmergeRoutine());
    }

    // =============================================
    // Damage & Death
    // =============================================

    /// <summary>
    /// Dipanggil dari luar (player dash, boss attack, dll)
    /// </summary>
    public void TakeHit(int damage = 1)
    {
        if (isDead) return;
        if (currentState == CrabState.Dying || currentState == CrabState.Dead) return;

        currentHealth -= damage;
        SoundManager.Instance?.PlaySFX(sfxHit);

        if (hitParticlePrefab != null)
            Instantiate(hitParticlePrefab, transform.position, Quaternion.identity);

        StartCoroutine(FlashRoutine());

        if (currentHealth <= 0)
            StartCoroutine(DieRoutine());
    }

    private IEnumerator DieRoutine()
    {
        if (isDead) yield break;
        isDead = true;
        currentState = CrabState.Dead;

        //StopAllCoroutines(); // hentikan semua coroutine lain

        // Restart coroutine die karena StopAllCoroutines ikut menghentikannya
        SoundManager.Instance?.PlaySFX(sfxDeath);
        CameraShake.Instance?.Shake(0.2f, 0.1f);

        if (deathParticlePrefab != null)
            Instantiate(deathParticlePrefab, transform.position, Quaternion.identity);

        // Animasi mati: kecil lalu hilang
        float elapsed = 0f;
        float duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, t);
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

        // Cek apakah player menabrak dalam keadaan dash
        PlayerDash dash = col.gameObject.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            TakeHit(currentHealth); // langsung mati kena dash
            return;
        }

        // Cek apakah kepiting menabrak player (beri damage + knockback)
        PlayerHealth ph = col.gameObject.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            // Jangan damage atau knockback player yang sudah mati —
            // mencegah kepiting mengganggu animasi kematian player.
            if (ph.IsDead) return;

            ph.TakeDamage(damageToPlayer, DeathCause.EatenByEnemy);

            PlayerKnockback knockback = col.gameObject.GetComponent<PlayerKnockback>();
            if (knockback != null)
            {
                Vector2 dir = (col.transform.position
                              - transform.position).normalized;
                knockback.ApplyKnockback(dir, knockbackForce, knockbackDuration);
            }
        }
    }

    // =============================================
    // Trigger (untuk serangan boss yang pakai OverlapCircle / Trigger collider)
    // =============================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;

        // Kena Rocket boss
        if (other.GetComponent<BossRocket>() != null)
        {
            TakeHit(currentHealth);
            return;
        }

        // Kena ShockwaveDamage (dari BossAttackShockwave)
        if (other.GetComponent<ShockwaveDamage>() != null)
        {
            TakeHit(currentHealth);
            return;
        }

        // Kena rantai jangkar boss
        if (other.GetComponent<AnchorChainHitbox>() != null)
        {
            TakeHit(currentHealth);
            return;
        }
    }

    // Fungsi baru untuk menerima perintah arah dari Spawner
    public void SetInitialDirection(bool moveRight)
    {
        movingRight = moveRight;
    }

    public void TakeHit(float damage)
    {
        if (currentState == CrabState.Dying || currentState == CrabState.Dead) return;

        currentHealth -= damage;

        // Mainkan efek dari data
        if (data.hitParticlePrefab != null) Instantiate(data.hitParticlePrefab, transform.position, Quaternion.identity);
        if (data.hitSound != null) SoundManager.Instance?.PlaySFX(data.hitSound);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        currentState = CrabState.Dying;

        // Mainkan efek mati dari data
        if (data.deathParticlePrefab != null) Instantiate(data.deathParticlePrefab, transform.position, Quaternion.identity);
        if (data.deathSound != null) SoundManager.Instance?.PlaySFX(data.deathSound);

        // Tambah skor ke GameData
        GameManager.Instance?.Data.AddScore(data.scoreValue);

        // Catat di Archive (Discover & Defeat)
        GameManager.Instance?.Data.DiscoverEnemy(data.enemyID);
        // GameManager.Instance?.Data.DefeatEnemy(data.enemyID); // (Buat fungsi ini di GameData jika belum ada)

        // Hancurkan / Mainkan animasi mati
        Destroy(gameObject, 0.1f);
    }

    // =============================================
    // Gizmos debug
    // =============================================

    private void OnDrawGizmosSelected()
    {
        // Rentang patroli
        Gizmos.color = Color.yellow;
        Vector2 origin = Application.isPlaying ? patrolOrigin : (Vector2)transform.position;
        Gizmos.DrawLine(origin + Vector2.left * patrolRange,
                        origin + Vector2.right * patrolRange);

        // Rentang deteksi
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Ground check
        Gizmos.color = Color.green;
        Vector2 checkOrigin = groundCheckPoint != null
            ? (Vector2)groundCheckPoint.position
            : (Vector2)transform.position + Vector2.down * 0.4f;
        Gizmos.DrawLine(checkOrigin, checkOrigin + Vector2.down * groundCheckDistance);
    }
}
