using UnityEngine;
using System.Collections;

public class BossCinematic : MonoBehaviour
{
    public static BossCinematic Instance { get; private set; }

    [Header("References")]
    [SerializeField] private BossManager bossManager;
    [SerializeField] private BossMovement bossMovement;
    [SerializeField] private BossVisual bossVisual;
    [SerializeField] private Transform bossTransform;
    [SerializeField] private Transform playerTransform;

    [Header("Dialog — gunakan DialogueScene")]
    [SerializeField] private DialogueScene introDialogue;
    [SerializeField] private DialogueScene phase2Dialogue;
    [SerializeField] private DialogueScene phase3Dialogue;
    [SerializeField] private DialogueScene deathDialogue;

    [Header("Boss Info")]
    [SerializeField] private string bossName = "Kapal Tua";
    [SerializeField] private string bossSubtitle = "Penjaga Laut Hitam";

    [Header("UI Hiding")]
    [SerializeField] private CanvasGroup gameplayHUDGroup; // Drag GameObject 'GameplayHUD' ke sini
    [SerializeField] private float uiFadeDuration = 0.5f;

    [Header("Player Cinematic")]
    [SerializeField] private PlayerCinematicMovement playerCinematicMovement;
    [SerializeField] private Transform stageCenter;

    [Header("Slow Motion")]
    [SerializeField] private float slowMotionScale = 0.2f;
    [SerializeField] private float slowMotionDuration = 1.5f;

    [Header("Explosion")]
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private int explosionCount = 6;
    [SerializeField] private float explosionInterval = 0.4f;

    [Header("Music")]
    [SerializeField] private AudioClip bossMusic;
    [SerializeField] private AudioClip victoryMusic;


    private bool isPlayingCinematic = false;
    private Rigidbody2D playerRb;
    private bool playerRbSimulatedBeforeFreeze = true;
    private float playerGravityBeforeFreeze = 1f;

    private void Awake()
    {
        Instance = this;
        playerRb = playerTransform?.GetComponent<Rigidbody2D>();
        
    }

    // ==============================
    // INTRO
    // ==============================

    public IEnumerator PlayIntro()
    {
        isPlayingCinematic = true;
        FreezeGameplay();

        yield return StartCoroutine(FadeHUD(0f));

        // 1, 2, & 3. Fokus ke Boss -> Tunggu Sebentar -> Pindah ke Tengah Stage sambil Zoom Out
        // (Fungsi ini sudah menangani ketiganya berkat update di BossCameraZoom sebelumnya)
        yield return StartCoroutine(
            BossCameraZoom.Instance.ZoomToTargetThenStage(bossTransform, 3f, 0.5f)
        );

        // 4. Dialog Berjalan (Posisi kamera sedang memperlihatkan Stage)
        if (introDialogue != null)
        {
            yield return StartCoroutine(PlayDialogueAndWait(introDialogue));
        }

        // Efek transisi masuk ke pengenalan Boss (Slow mo & Musik)
        yield return StartCoroutine(SlowMotion(0.3f, 0.8f));
        SoundManager.Instance?.PlayMusic(bossMusic, 1f, true);

        // 5. Menampilkan nama boss
        yield return StartCoroutine(
            BossNameUI.Instance.ShowBossName(bossName, bossSubtitle)
        );

        // 6. Tunggu sebentar setelah nama boss menghilang
        // (Bisa disesuaikan durasinya, misalnya 1 atau 1.5 detik)
        yield return new WaitForSecondsRealtime(1.0f);

        // 7. Kamera kembali ke Player
        BossCameraZoom.Instance.ReturnToPlayer();

        // Tambahan: Tunggu sebentar (misal 0.8 detik) agar animasi kamera 
        // yang bergerak kembali ke Player selesai sebelum control dikembalikan
        yield return new WaitForSecondsRealtime(0.8f);

        yield return StartCoroutine(FadeHUD(1f));

        // Unfreeze dan mulai battle
        UnfreezeGameplay();
        isPlayingCinematic = false;
        bossManager.StartBattle();
    }

    // ==============================
    // PHASE CHANGE
    // ==============================

    public IEnumerator PlayPhaseTransition(int phase)
    {
        isPlayingCinematic = true;

        FreezeGameplay();

        // 1. Pause battle sementara
        bossManager.PauseBattle();
        SetPlayerControl(false);

        // 2. Suruh player bergerak ke tengah
        if (playerCinematicMovement != null && stageCenter != null)
        {
            yield return StartCoroutine(playerCinematicMovement.MoveToPosition(stageCenter.position, 0.8f));
        }

        // 2. Slow motion
        yield return StartCoroutine(
            SlowMotion(slowMotionScale, slowMotionDuration)
        );

        // 3. Zoom ke boss lalu pindah ke tengah stage
        yield return StartCoroutine(
            BossCameraZoom.Instance.ZoomToTargetThenStage(bossTransform, 3.5f, 0.3f)
        );

        // 4. Teks fase muncul
        string subText = phase == 2
            ? "Semakin Agresif!"
            : "OVERDRIVE!";

        yield return StartCoroutine(
            PhaseTransitionUI.Instance.ShowPhaseTransition(phase, subText)
        );

        // 5. Dialog fase
        DialogueScene dialogue = phase == 2 ? phase2Dialogue : phase3Dialogue;

        if (dialogue != null)
        {
            // Bugfix: menggunakan variabel dialogue yang benar
            yield return StartCoroutine(PlayDialogueAndWait(dialogue));
        }

        // KEMBALIKAN kamera ke player
        BossCameraZoom.Instance.ReturnToPlayer();

        // 6. Resume battle
        UnfreezeGameplay();
        SetPlayerControl(true);
        bossManager.ResumeBattle();
        isPlayingCinematic = false;
    }

    // ==============================
    // DEATH
    // ==============================

    public IEnumerator PlayDeathSequence()
    {
        isPlayingCinematic = true;

        FreezeGameplay();

        // 1. Nonaktifkan player dan battle
        SetPlayerControl(false);
        bossMovement.StopPatrol();

        // 2. Slow motion dramatis
        yield return StartCoroutine(SlowMotion(0.1f, 2f));

        // 3. Zoom ke boss
        BossCameraZoom.Instance.SetZoom(3f);
        yield return new WaitForSecondsRealtime(0.5f);

        // 4. Dialog terakhir boss
        if (deathDialogue != null)
        {
            yield return StartCoroutine(PlayDialogueAndWait(deathDialogue));
        }

        // 5. Ledakan bertahap
        yield return StartCoroutine(PlayExplosions());

        // 6. Zoom out
        BossCameraZoom.Instance.ResetZoom();
        yield return new WaitForSecondsRealtime(0.5f);

        // 7. Ganti musik ke victory
        SoundManager.Instance?.PlayMusic(victoryMusic, 1f, true);

        // 8. Layar gelap
        yield return StartCoroutine(Transition.Instance.FadeToBlackOnly());

        yield return new WaitForSecondsRealtime(1f);

        // 9. Tampilkan result
        GameManager.Instance?.CompleteCurrentLevel();
        ResultUI.Instance?.Show(new ResultConfig
        {
            title = "Boss Dikalahkan!",
            continueButtonText = "Lanjut",
            nextSceneName = "Map",
            showRetry = true,
            showContinue = true
        });

        // Lepaskan overlay hitam setelah ResultUI mulai tampil
        // agar result ter-reveal oleh fade transition, bukan tertutup permanen.
        Transition.Instance?.FadeIn();

        isPlayingCinematic = false;
    }

    // ==============================
    // Helper
    // ==============================

    private IEnumerator SlowMotion(float targetScale, float duration)
    {
        // Masuk slow motion
        float elapsed = 0f;
        while (elapsed < 0.1f)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(1f, targetScale, elapsed / 0.1f);
            yield return null;
        }
        Time.timeScale = targetScale;

        // Tahan
        yield return new WaitForSecondsRealtime(duration);

        // Keluar slow motion
        elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(targetScale, 1f, elapsed / 0.3f);
            yield return null;
        }
        Time.timeScale = 1f;
    }

    private IEnumerator PlayExplosions()
    {
        if (explosionPrefab == null) yield break;

        for (int i = 0; i < explosionCount; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-2f, 2f), Random.Range(-1f, 1f), 0f);
            Instantiate(explosionPrefab, bossTransform.position + offset, Quaternion.identity);
            CameraShake.Instance?.Shake(0.3f, 0.2f + i * 0.05f);
            yield return new WaitForSecondsRealtime(explosionInterval);
        }

        // Ledakan final besar
        CameraShake.Instance?.Shake(1f, 0.8f);
        Instantiate(explosionPrefab, bossTransform.position, Quaternion.identity);

        yield return new WaitForSecondsRealtime(0.5f);

        // Sembunyikan sprite boss
        foreach (var sr in bossTransform.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.enabled = false;
        }
    }

    private void SetPlayerControl(bool enabled)
    {
        PlayerFollowMouse movement = playerTransform?.GetComponent<PlayerFollowMouse>();
        PlayerDash dash = playerTransform?.GetComponent<PlayerDash>();
        PlayerHealth health = playerTransform?.GetComponent<PlayerHealth>();

        if (movement != null) movement.enabled = enabled;
        if (dash != null) dash.enabled = enabled;
        if (health != null) health.SetInvincible(!enabled);
    }

    public bool IsPlayingCinematic => isPlayingCinematic;

    private IEnumerator PlayDialogueAndWait(DialogueScene dialogue)
    {
        if (dialogue == null) yield break;

        DialogueManager.Instance?.StartDialogue(dialogue);
        yield return null;
        yield return new WaitUntil(() => DialogueManager.Instance != null && !DialogueManager.Instance.IsDialogueActive);
    }

    private void FreezeGameplay()
    {
        SetPlayerControl(false);
        if (playerRb != null)
        {
            playerRbSimulatedBeforeFreeze = playerRb.simulated;
            playerGravityBeforeFreeze = playerRb.gravityScale;
            playerRb.linearVelocity = Vector2.zero;
            playerRb.angularVelocity = 0f;
            playerRb.gravityScale = 0f;
            playerRb.simulated = false;
        }

        bossMovement?.PausePatrol();
        if (bossManager != null) bossManager.PauseBattle();
    }

    private void UnfreezeGameplay()
    {
        SetPlayerControl(true);
        if (playerRb != null)
        {
            playerRb.simulated = playerRbSimulatedBeforeFreeze;
            PlayerWaterPhysics waterPhysics = playerTransform?.GetComponent<PlayerWaterPhysics>();
            playerRb.gravityScale = waterPhysics != null ? (waterPhysics.IsInWater ? 0f : playerGravityBeforeFreeze) : playerGravityBeforeFreeze;
            playerRb.linearVelocity = Vector2.zero;
            playerRb.angularVelocity = 0f;
        }

        bossMovement?.ResumePatrol();
        if (bossManager != null) bossManager.ResumeBattle();
    }

    // Fungsi untuk menyembunyikan/menampilkan HUD
    private IEnumerator FadeHUD(float targetAlpha)
    {
        if (gameplayHUDGroup == null) yield break;

        float startAlpha = gameplayHUDGroup.alpha;
        float elapsed = 0f;

        while (elapsed < uiFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            gameplayHUDGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / uiFadeDuration);
            yield return null;
        }

        gameplayHUDGroup.alpha = targetAlpha;

        // Matikan raycast agar UI tidak bisa diklik saat transparan
        gameplayHUDGroup.blocksRaycasts = (targetAlpha > 0.5f);
    }
}
