using System.Collections;
using Unity.VisualScripting;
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
    [SerializeField] private BossHealthBarUI bossUI;
    [SerializeField] private BossCore bossCore; // tambahkan field ini
    [SerializeField] private BossCinematic bossCinematic;
    [SerializeField] private BossAttackBomb attackBomb;

    [Header("Target")]
    [SerializeField] private Transform playerTransform;

    [Header("Fase timing")]
    [SerializeField] private float attackInterval = 3f;  // jeda antar serangan
    [SerializeField] private float phase2Interval = 2f;
    [SerializeField] private float phase3Interval = 1.5f;

    [Header("Arena Bounds")]
    [Tooltip("Batas kiri map agar bos boleh menyerang")]
    [SerializeField] private float attackMinX = -8f;
    [Tooltip("Batas kanan map agar bos boleh menyerang")]
    [SerializeField] private float attackMaxX = 8f;

    private bool isBattleActive = false;
    private bool isAttacking = false;
    private int lastAttackIndex = -1;
    private Coroutine battleCoroutine;
    private Coroutine disruptCoroutine;
    private bool isDisrupting = false;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Set player reference ke bomb attack
        attackBomb?.SetPlayer(playerTransform);

        if (bossCore != null)
        {
            bossCore.onCoreInterrupted.AddListener(attackShockwave.InterruptAttack);
            // Tambahkan listener baru ini agar tembakan berhenti jika core hancur duluan
            bossCore.onCoreInterrupted.AddListener(StopDisruption);
        }
    }

    // Tambahkan method
    public void PauseBattle()
    {
        isBattleActive = false;
    }

    public void ResumeBattle()
    {
        isBattleActive = true;
        if (battleCoroutine != null) StopCoroutine(battleCoroutine);
        battleCoroutine = StartCoroutine(BattleLoop());
    }

    // Update StartBattle — lewat cinematic dulu
    public void StartBattle()
    {
        bossUI?.ShowHealthBar();

        if (isBattleActive) return;

        Debug.Log("StartBattle — memanggil ShowHealthBar");
        isBattleActive = true;

        if (bossUI == null)
            Debug.LogError("bossUI null di BossManager!");

        if (battleCoroutine != null) StopCoroutine(battleCoroutine);
        battleCoroutine = StartCoroutine(BattleLoop());
    }


    private IEnumerator BattleLoop()
    {
        while (isBattleActive && !bossHealth.IsDead)
        {
            if (!isAttacking)
            {
                float interval = bossHealth.Phase switch
                {
                    2 => phase2Interval,
                    3 => phase3Interval,
                    _ => attackInterval
                };

                // 1. Tunggu waktu cooldown jeda antar serangan
                yield return new WaitForSeconds(interval);

                // --- TAMBAHAN BARU: Tahan serangan jika bos masih di luar layar ---
                // Loop ini akan terus berputar (menunggu) selama posisi X bos berada di luar batas attackMinX dan attackMaxX
                while (bossMovement.transform.position.x < attackMinX ||
                       bossMovement.transform.position.x > attackMaxX)
                {
                    yield return null; // Tunggu frame berikutnya
                }

                // 2. Jika kode sampai ke sini, berarti bos sudah di dalam layar. Serang!
                yield return StartCoroutine(ExecuteNextAttack());
            }

            yield return null;
        }
    }

    private IEnumerator ExecuteNextAttack()
    {
        isAttacking = true;

        int attackIndex = ChooseAttack();
        lastAttackIndex = attackIndex;

        switch (attackIndex)
        {
            case 0:
                yield return StartCoroutine(attackAnchor.ExecuteAttack());
                break;
            case 1:
                yield return StartCoroutine(attackRocket.ExecuteAttack(playerTransform));
                break;
            case 2:
                if (bossHealth.Phase >= 2)
                {
                    disruptCoroutine = StartCoroutine(DisruptDuringCharge());
                }

                // Bos mulai charge
                yield return StartCoroutine(
                    attackShockwave.ExecuteAttack(
                        playerTransform, bossHealth.Phase));

                // --- PENTING: Hentikan serangan gangguan jika charge selesai (meledak) ---
                StopDisruption();
                break;
            case 3:
                yield return StartCoroutine(attackBomb.ExecuteAttack(bossHealth.Phase));
                break;
        }

        isAttacking = false;
    }

    private int ChooseAttack()
    {
        switch (bossHealth.Phase)
        {
            case 1:
                // Fase 1 — tidak ada bom
                return (lastAttackIndex + 1) % 3;

            case 2:
                // Fase 2 — tambahkan bom (index 3)
                int[] phase2Attacks = { 0, 1, 2, 3 };
                return phase2Attacks[Random.Range(0,
                       phase2Attacks.Length)];

            case 3:
                // Fase 3 — tidak ada jangkar, lebih sering bom
                float roll = Random.value;
                if (roll < 0.35f) return 1;      // roket 35%
                else if (roll < 0.65f) return 3; // bom 30%
                else return 2;                    // shockwave 35%

            default:
                return 0;
        }
    }

    // Dipanggil dari BossHealth.onPhase2
    public void OnPhase2()
    {
        Debug.Log("OnPhase2 dipanggil");
        StartCoroutine(bossVisual.FlashDamage());
        bossVisual.SetHullDamaged();
        attackRocket.SetRocketCount(2);
        StartCoroutine(bossCinematic.PlayPhaseTransition(2));
    }

    // Dipanggil dari BossHealth.onPhase3
    public void OnPhase3()
    {
        StartCoroutine(bossVisual.FlashDamage());
        CameraShake.Instance?.Shake(0.8f, 0.5f);

        // --- MODIFIKASI: Ubah roket menjadi 3 buah dan bentuk jari ayam ---
        if (attackRocket != null)
        {
            attackRocket.SetRocketCount(3);
            attackRocket.SetSpreadMode(true);
        }

        StartCoroutine(bossCinematic.PlayPhaseTransition(3));
    }

    // Dipanggil dari BossHealth.onDeath
    // Update OnBossDeath
    public void OnBossDeath()
    {
        isBattleActive = false;
        if (battleCoroutine != null)
            StopCoroutine(battleCoroutine);

        // Report objective boss selesai ke TutorialManager
        TutorialManager.Instance?.ReportCustomObjective("BossDefeated");

        // Cinematic death sequence
        StartCoroutine(bossCinematic.PlayDeathSequence());
    }

    private IEnumerator DeathSequence()
    {
        bossMovement.StopPatrol();
        CameraShake.Instance?.Shake(1f, 0.6f);

        // Flash berulang
        for (int i = 0; i < 5; i++)
        {
            yield return StartCoroutine(bossVisual.FlashDamage());
            yield return new WaitForSeconds(0.2f);
        }

        yield return new WaitForSeconds(1f);

        // Tampilkan result
        GameManager.Instance?.CompleteCurrentLevel();
        ResultUI.Instance?.Show(new ResultConfig
        {
            title = "Boss Dikalahkan!",
            continueButtonText = "Lanjut",
            nextSceneName = "Maps",
            showRetry = true,
            showContinue = true
        });
    }

    private void StopDisruption()
    {
        isDisrupting = false; // Matikan loop
        if (disruptCoroutine != null)
        {
            StopCoroutine(disruptCoroutine);
            disruptCoroutine = null;
        }
    }

    private IEnumerator DisruptDuringCharge()
    {
        isDisrupting = true;
        // Jeda awal sebelum mulai menembak
        yield return new WaitForSeconds(0.4f);

        // Akan terus berulang selama isDisrupting bernilai true
        while (isDisrupting)
        {
            if (bossHealth.Phase == 2)
            {
                // Tembak roket, lalu tunggu sampai roket selesai ditembakkan
                yield return StartCoroutine(attackRocket.ExecuteAttack(playerTransform));

                // Jeda setengah detik sebelum tembak roket lagi
                yield return new WaitForSeconds(0.5f);
            }
            else if (bossHealth.Phase == 3)
            {
                // Tembak roket jari ayam
                yield return StartCoroutine(attackRocket.ExecuteAttack(playerTransform));

                // Pastikan belum disela sebelum menjatuhkan bom
                if (!isDisrupting) break;

                // Jatuhkan bom acak
                yield return StartCoroutine(attackBomb.ExecuteAttack(bossHealth.Phase));

                // Jeda sebelum mengulang roket lagi
                yield return new WaitForSeconds(0.5f);
            }
        }
    }
}