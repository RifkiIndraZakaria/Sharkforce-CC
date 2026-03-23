using UnityEngine;
using System.Collections;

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

    private void Awake()
    {
        Instance = this;
    }

    // Dipanggil setelah cutscene/dialog selesai
    public void StartBattle()
    {
        Debug.Log("Sudah mulai");
        isBattleActive = true;
        bossUI?.ShowHealthBar();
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
                yield return StartCoroutine(
                    attackAnchor.ExecuteAttack());
                break;
            case 1:
                yield return StartCoroutine(
                    attackRocket.ExecuteAttack(playerTransform));
                break;
            case 2:
                yield return StartCoroutine(
                    attackShockwave.ExecuteAttack());
                break;
        }

        isAttacking = false;
    }

    private int ChooseAttack()
    {
        switch (bossHealth.Phase)
        {
            case 1:
                // Bergantian — tidak acak penuh
                return (lastAttackIndex + 1) % 3;

            case 2:
                // Lebih acak, bisa kombinasi
                return Random.Range(0, 3);

            case 3:
                // Fase 3 — tidak ada jangkar (sudah hancur)
                // Lebih sering roket
                return Random.value < 0.6f ? 1 : 2;

            default:
                return 0;
        }
    }

    // Dipanggil dari BossHealth.onPhase2
    public void OnPhase2()
    {
        StartCoroutine(bossVisual.FlashDamage());
        bossVisual.SetHullDamaged();

        // --- MODIFIKASI: Panggil fungsi yang baru dibuat untuk mengubah jumlah roket ---
        attackRocket.SetRocketCount(2);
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
    }

    // Dipanggil dari BossHealth.onDeath
    public void OnBossDeath()
    {
        isBattleActive = false;
        if (battleCoroutine != null)
            StopCoroutine(battleCoroutine);

        StartCoroutine(DeathSequence());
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
}