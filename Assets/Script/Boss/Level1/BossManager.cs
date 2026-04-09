using System.Collections;
using UnityEngine;

public class BossManager : MonoBehaviour
{
    public static BossManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossMovement bossMovement;
    [SerializeField] private BossVisual bossVisual;
    [SerializeField] private BossAttackAnchor attackAnchor;
    [SerializeField] private BossAttackRocket attackRocket;
    [SerializeField] private BossAttackShockwave attackShockwave;
    [SerializeField] private BossAttackDrone attackDrone;
    [SerializeField] private BossHealthBarUI bossUI;
    [SerializeField] private BossCore bossCore;
    [SerializeField] private BossCinematic bossCinematic;
    [SerializeField] private BossAttackBomb attackBomb;

    [Header("Target")]
    [SerializeField] private Transform playerTransform;

    [Header("Fase timing")]
    [SerializeField] private float attackInterval = 3f;
    [SerializeField] private float phase2Interval = 2f;
    [SerializeField] private float phase3Interval = 1.5f;

    [Header("Attack Bounds (Menghadap Kanan)")]
    [SerializeField] private float attackRightMinX = -8f;
    [SerializeField] private float attackRightMaxX = 0f;

    [Header("Attack Bounds (Menghadap Kiri)")]
    [SerializeField] private float attackLeftMinX = 0f;
    [SerializeField] private float attackLeftMaxX = 8f;

    private bool isBattleActive = false;
    private bool isAttacking = false;

    // ── FIX BUG 1: flag khusus untuk interrupt serangan yang sedang berjalan ──
    // Berbeda dengan isBattleActive yang menghentikan loop,
    // isAttackInterrupted menghentikan serangan yang SUDAH TERLANJUR JALAN.
    private bool isAttackInterrupted = false;

    private readonly BossAttackPlanner attackPlanner = new BossAttackPlanner();
    private Coroutine battleCoroutine;
    private Coroutine currentAttackCoroutine;   // simpan referensi serangan aktif
    private Coroutine disruptCoroutine;
    private bool isDisrupting = false;

    // Cache PlayerHealth agar tidak FindAnyObjectByType tiap frame
    private PlayerHealth playerHealth;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        attackBomb?.SetPlayer(playerTransform);

        // Cache komponen player
        if (playerTransform != null)
            playerHealth = playerTransform.GetComponent<PlayerHealth>();

        if (bossCore != null)
        {
            bossCore.onCoreInterrupted.AddListener(attackShockwave.InterruptAttack);
            bossCore.onCoreInterrupted.AddListener(StopDisruption);
        }

        // ── FIX BUG 2: Daftarkan listener ke onDeath player ──
        // Saat player mati, seluruh serangan boss dihentikan.
        if (playerHealth != null)
            playerHealth.onDeath.AddListener(OnPlayerDeath);
    }

    // ==============================
    // Battle Control
    // ==============================

    public void PauseBattle()
    {
        isBattleActive = false;
        // Hentikan serangan yang sedang berjalan juga
        InterruptCurrentAttack();
        attackDrone?.StopDroneLoop();
    }

    public void ResumeBattle()
    {
        isAttackInterrupted = false;
        isBattleActive = true;
        attackDrone?.StartDroneLoop(bossHealth);
        if (battleCoroutine != null) StopCoroutine(battleCoroutine);
        battleCoroutine = StartCoroutine(BattleLoop());
    }

    public void StartBattle()
    {
        bossUI?.ShowHealthBar();
        if (isBattleActive) return;

        isBattleActive = true;
        isAttackInterrupted = false;

        // Mulai loop drone secara independen
        attackDrone?.StartDroneLoop(bossHealth);

        if (battleCoroutine != null) StopCoroutine(battleCoroutine);
        battleCoroutine = StartCoroutine(BattleLoop());
    }

    // ── FIX BUG 2: Dipanggil saat player mati ──────────────────
    private void OnPlayerDeath()
    {
        // Hentikan seluruh battle, tidak perlu resume lagi
        isBattleActive = false;
        InterruptCurrentAttack();
        StopDisruption();
        attackDrone?.StopDroneLoop();
        attackDrone?.DestroyAllDrones();

        if (battleCoroutine != null)
        {
            StopCoroutine(battleCoroutine);
            battleCoroutine = null;
        }
    }

    // ── FIX BUG 1: Hentikan serangan yang sedang berjalan ───────
    /// <summary>
    /// Menghentikan serangan yang sedang aktif (shockwave, anchor, dsb).
    /// Dipanggil saat phase transition mulai ATAU player mati.
    /// </summary>
    private void InterruptCurrentAttack()
    {
        isAttackInterrupted = true;

        // Hentikan coroutine serangan aktif
        if (currentAttackCoroutine != null)
        {
            StopCoroutine(currentAttackCoroutine);
            currentAttackCoroutine = null;
        }

        // Khusus shockwave: panggil InterruptAttack() agar
        // visual dan state-nya ikut di-reset dengan benar
        attackShockwave?.InterruptAttack();

        isAttacking = false;
    }

    // ==============================
    // Battle Loop
    // ==============================

    private IEnumerator BattleLoop()
    {
        while (isBattleActive && !bossHealth.IsDead)
        {
            // ── FIX BUG 2: Cek player hidup di setiap iterasi loop ──
            if (playerHealth != null && playerHealth.IsDead)
                yield break;

            if (!isAttacking)
            {
                float interval = bossHealth.Phase switch
                {
                    2 => phase2Interval,
                    3 => phase3Interval,
                    _ => attackInterval
                };

                yield return new WaitForSeconds(interval);

                // Cek ulang setelah interval (bisa saja mati saat menunggu)
                if (!isBattleActive) yield break;
                if (playerHealth != null && playerHealth.IsDead) yield break;

                // Tunggu boss masuk area serang berdasarkan arah hadapnya
                while (!IsBossInAttackZone())
                {
                    if (!isBattleActive) yield break;
                    yield return null;
                }

                // Jalankan serangan — simpan referensinya agar bisa di-interrupt
                currentAttackCoroutine = StartCoroutine(ExecuteNextAttack());
                yield return currentAttackCoroutine;
                currentAttackCoroutine = null;
            }

            yield return null;
        }
    }

    private IEnumerator ExecuteNextAttack()
    {
        isAttacking = true;
        isAttackInterrupted = false;

        int attackIndex = attackPlanner.ChooseNext(bossHealth.Phase);

        switch (attackIndex)
        {
            case BossAttackConstants.ANCHOR:
                yield return StartCoroutine(attackAnchor.ExecuteAttack());
                break;

            case BossAttackConstants.ROCKET:
                yield return StartCoroutine(
                    attackRocket.ExecuteAttack(playerTransform));
                break;

            case BossAttackConstants.SHOCKWAVE:
                if (bossHealth.Phase >= 2)
                    disruptCoroutine = StartCoroutine(DisruptDuringCharge());

                yield return StartCoroutine(
                    attackShockwave.ExecuteAttack(playerTransform, bossHealth.Phase));

                StopDisruption();
                break;

            case BossAttackConstants.BOMB:
                yield return StartCoroutine(
                    attackBomb.ExecuteAttack(bossHealth.Phase));
                break;
        }

        // Hanya set false jika serangan selesai normal (bukan di-interrupt)
        if (!isAttackInterrupted)
            isAttacking = false;
    }

    // ==============================
    // Phase Events
    // ==============================

    public void OnPhase2()
    {
        Debug.Log("OnPhase2 dipanggil");
        StartCoroutine(bossVisual.FlashDamage());
        bossVisual.SetHullDamaged();
        attackRocket.SetRocketCount(2);

        // ── FIX BUG 1: Interrupt serangan SEBELUM mulai cinematic ──
        // Ini memastikan shockwave yang sedang charge langsung berhenti
        InterruptCurrentAttack();
        StopDisruption();

        StartCoroutine(bossCinematic.PlayPhaseTransition(2));
    }

    public void OnPhase3()
    {
        StartCoroutine(bossVisual.FlashDamage());
        CameraShake.Instance?.Shake(0.8f, 0.5f);

        if (attackRocket != null)
        {
            attackRocket.SetRocketCount(3);
            attackRocket.SetSpreadMode(true);
        }

        // ── FIX BUG 1: Interrupt serangan SEBELUM mulai cinematic ──
        InterruptCurrentAttack();
        StopDisruption();

        StartCoroutine(bossCinematic.PlayPhaseTransition(3));
    }

    public void OnBossDeath()
    {
        isBattleActive = false;
        InterruptCurrentAttack();
        StopDisruption();
        attackDrone?.StopDroneLoop();
        attackDrone?.DestroyAllDrones();

        if (battleCoroutine != null)
        {
            StopCoroutine(battleCoroutine);
            battleCoroutine = null;
        }

        ObjectiveManager.Instance?.ReportCustomObjective("BossDefeated");
        StartCoroutine(bossCinematic.PlayDeathSequence());
    }

    // ==============================
    // Disruption (serangan sela saat charge)
    // ==============================

    private void StopDisruption()
    {
        isDisrupting = false;
        if (disruptCoroutine != null)
        {
            StopCoroutine(disruptCoroutine);
            disruptCoroutine = null;
        }
    }

    private IEnumerator DisruptDuringCharge()
    {
        isDisrupting = true;
        yield return new WaitForSeconds(0.4f);

        while (isDisrupting)
        {
            // ── FIX BUG 2: Cek player hidup di dalam loop disruption juga ──
            if (playerHealth != null && playerHealth.IsDead) yield break;

            if (bossHealth.Phase == 2)
            {
                yield return StartCoroutine(
                    attackRocket.ExecuteAttack(playerTransform));
                yield return new WaitForSeconds(0.5f);
            }
            else if (bossHealth.Phase == 3)
            {
                yield return StartCoroutine(
                    attackRocket.ExecuteAttack(playerTransform));

                if (!isDisrupting) break;

                yield return StartCoroutine(
                    attackBomb.ExecuteAttack(bossHealth.Phase));

                yield return new WaitForSeconds(0.5f);
            }
        }
    }
    private bool IsBossInAttackZone()
    {
        float currentX = bossMovement.transform.position.x;
        bool isFacingRight = bossMovement.IsFacingRight();

        if (isFacingRight)
        {
            // Jika menghadap kanan, gunakan batas kanan
            return currentX >= attackRightMinX && currentX <= attackRightMaxX;
        }
        else
        {
            // Jika menghadap kiri, gunakan batas kiri
            return currentX >= attackLeftMinX && currentX <= attackLeftMaxX;
        }
    }
    // ==============================
    // Cleanup
    // ==============================

    private void OnDestroy()
    {
        // Lepas listener agar tidak error saat scene berpindah
        if (playerHealth != null)
            playerHealth.onDeath.RemoveListener(OnPlayerDeath);
    }
}
