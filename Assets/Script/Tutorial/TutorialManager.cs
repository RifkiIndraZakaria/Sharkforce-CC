using UnityEngine;
using System.Collections;
using System.Linq;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("Data")]
    [SerializeField] private TutorialData tutorialData;
    [SerializeField] private TutorialUI tutorialUI;
    [SerializeField] private TutorialStepOverride stepOverride;

    [SerializeField] private bool showResultOnComplete = true;

    public bool IsTutorialActive => isTutorialActive;

    private int currentStepIndex = 0;
    private bool isWaitingObjective = false;
    private bool isTutorialActive = false;
    private bool isCompleting = false;

    private PlayerFollowMouse playerMovement;
    private PlayerHealth playerHealth;
    private Vector2 playerStartPosition;

    private TutorialStep CurrentStep =>
        tutorialData.steps[currentStepIndex];

    private ObjectiveData[] CurrentObjectives =>
        CurrentStep.objectives;

    private void Awake() { Instance = this; }

    private void Start()
    {
        playerMovement = FindAnyObjectByType<PlayerFollowMouse>();
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        StartTutorial();
    }

    // ==============================
    // Start
    // ==============================

    public void StartTutorial()
    {
        if (tutorialData == null ||
            tutorialData.steps.Length == 0) return;

        isTutorialActive = true;
        currentStepIndex = 0;
        ShowStep(currentStepIndex);
    }

    // ==============================
    // Show Step
    // ==============================

private void ShowStep(int index)
    {
        if (index >= tutorialData.steps.Length)
        {
            CompleteTutorial();
            return;
        }

        TutorialStep step = tutorialData.steps[index];
        isWaitingObjective = false;
        isCompleting = false;

        if (step.objectives != null)
            foreach (var obj in step.objectives)
                obj.Reset();

        playerHealth?.SetInvincible(step.playerInvincible);

        PauseMenuUI pauseMenu = FindAnyObjectByType<PauseMenuUI>();
        if (pauseMenu != null && pauseMenu.IsPaused)
            pauseMenu.Resume();

        if (playerMovement != null)
            playerStartPosition = playerMovement.transform.position;

        // --- TAMBAHKAN BARIS INI ---
        // Panggil ApplyOverride di sini agar objek (seperti kapal boss) 
        // langsung aktif saat step ini dimulai, terlepas dari apakah ada objective atau tidak.
        stepOverride?.ApplyOverride(step);
        // ---------------------------

        // Step dengan waitForInput = false dan ada objective
        if (!step.waitForInput && step.objectives != null
            && step.objectives.Length > 0)
        {
            Time.timeScale = 1f;
            isTutorialActive = true;
            isWaitingObjective = true;

            // (Opsional) Blok kode override lama di sini bisa Anda hapus 
            // karena sudah ditangani oleh ApplyOverride di atas.
            
            tutorialUI.ShowObjectivesOnly(step.objectives);
            return;
        }

        // Normal — pause dan tampilkan panel teks
        Time.timeScale = 0f;
        tutorialUI.ShowStep(step);
    }

    // ==============================
    // Confirm
    // ==============================

    public void OnPlayerConfirm()
    {
        if (!isTutorialActive) return;
        if (tutorialData == null) return;
        if (currentStepIndex >= tutorialData.steps.Length) return;

        TutorialStep step = CurrentStep;
        if (step == null) return;

        bool hasObjectives = step.objectives != null &&
                             step.objectives.Length > 0;

        if (!hasObjectives)
        {
            if (step.triggerBossOnComplete)
            {
                Time.timeScale = 1f;
                playerHealth?.SetInvincible(false);
                tutorialUI.HidePanel();
                StartCoroutine(TriggerBossWithDelay());
                return;
            }

            NextStep();
            return;
        }

        if (!isWaitingObjective)
        {
            isWaitingObjective = true;
            Time.timeScale = 1f;

            var over = stepOverride?.GetOverride(step);
            if (over != null && over.objectsToActivate != null)
                foreach (var obj in over.objectsToActivate)
                    if (obj != null) obj.SetActive(true);

            tutorialUI.ShowObjectives(step.objectives);
        }
    }

    // ==============================
    // Boss trigger
    // ==============================

    private IEnumerator TriggerBossWithDelay()
    {
        yield return new WaitForSecondsRealtime(0.5f);

        if (BossCinematic.Instance != null)
            yield return StartCoroutine(BossCinematic.Instance.PlayIntro());
        else
            BossManager.Instance?.StartBattle();

        NextStep();
    }

    // ==============================
    // Update — cek objective Move
    // ==============================

    private void Update()
    {
        if (!isWaitingObjective || isCompleting) return;
        if (CurrentObjectives == null) return;

        foreach (var obj in CurrentObjectives)
        {
            if (obj.IsCompleted) continue;
            if (obj.objectiveType != TutorialObjectiveType.Move) continue;
            if (playerMovement == null) continue;

            Vector2 moved = (Vector2)playerMovement.transform.position
                            - playerStartPosition;
            float dot = Vector2.Dot(moved.normalized,
                            obj.moveDirection.normalized);

            if (dot > 0.5f && moved.magnitude >= obj.moveDistance)
                IncrementObjective(obj);
        }

        CheckAllObjectivesComplete();
    }

    // ==============================
    // Report methods
    // ==============================

    public void ReportDash()
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.Dash, "");
    }

    public void ReportDestroyObject(string tag)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.DestroyObject, tag);
    }

    public void ReportCollectItem(string tag)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.CollectItem, tag);
    }

    public void ReportEnterWater()
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.EnterWater, "");
    }

    public void ReportCustomObjective(string objectiveId)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.Custom, objectiveId);
    }

    private void ReportObjective(TutorialObjectiveType type, string tag)
    {
        if (CurrentObjectives == null) return;

        foreach (var obj in CurrentObjectives)
        {
            if (obj.IsCompleted) continue;
            if (obj.objectiveType != type) continue;
            if (!string.IsNullOrEmpty(obj.targetTag) &&
                obj.targetTag != tag) continue;

            IncrementObjective(obj);
            break;
        }
    }

    private void IncrementObjective(ObjectiveData obj)
    {
        obj.currentCount++;
        tutorialUI.UpdateObjectiveProgress(obj);

        if (obj.IsCompleted)
            tutorialUI.ShowSingleObjectiveComplete(obj);

        CheckAllObjectivesComplete();
    }

    private void CheckAllObjectivesComplete()
    {
        if (isCompleting) return;
        if (CurrentObjectives == null || CurrentObjectives.Length == 0) return;

        bool allDone = CurrentStep.requireAllObjectives
            ? CurrentObjectives.All(o => o.IsCompleted)
            : CurrentObjectives.Any(o => o.IsCompleted);

        if (allDone)
            StartCoroutine(CompleteStep());
    }

    // ==============================
    // Complete Step
    // ==============================

    private IEnumerator CompleteStep()
    {
        isCompleting = true;
        isWaitingObjective = false;

        SoundManager.Instance?.PlaySFX(CurrentStep.completionSound);
        tutorialUI.ShowAllObjectivesComplete();

        if (CurrentObjectives != null && CurrentObjectives.Length > 0)
            GameManager.Instance?.CompleteObjective(
                CurrentStep.objectiveScoreReward);

        yield return new WaitForSecondsRealtime(CurrentStep.completionDelay);

        // ── Cek boss step ──
        bool isBossStep = CurrentObjectives != null &&
                          CurrentObjectives.Any(o => o.targetTag == "BossDefeated");
        if (isBossStep)
        {
            yield return StartCoroutine(PlayCutsceneIfAny(CurrentStep));
            yield return StartCoroutine(PlayDialogueIfAny(CurrentStep));
            tutorialUI.HidePanel();
            isCompleting = false;
            yield break;
        }

        // ── Step dengan triggerBossOnComplete ──
        if (CurrentStep.triggerBossOnComplete)
        {
            Time.timeScale = 1f;
            playerHealth?.SetInvincible(false);
            tutorialUI.HidePanel();

            yield return new WaitForSecondsRealtime(0.5f);

            if (BossCinematic.Instance != null)
                yield return StartCoroutine(BossCinematic.Instance.PlayIntro());
            else
                BossManager.Instance?.StartBattle();

            NextStep();
            yield break;
        }

        // ── CUTSCENE setelah step selesai ──────────────────────────
        // Diputar sebelum dialog dan sebelum panel baru muncul.
        yield return StartCoroutine(PlayCutsceneIfAny(CurrentStep));

        // ── DIALOG setelah cutscene ────────────────────────────────
        yield return StartCoroutine(PlayDialogueIfAny(CurrentStep));

        // ── Putuskan apakah perlu HidePanel ──
        bool isLastStep = currentStepIndex >= tutorialData.steps.Length - 1;

        if (!isLastStep)
        {
            TutorialStep nextStep = tutorialData.steps[currentStepIndex + 1];
            bool nextNeedsPanel = nextStep.waitForInput ||
                                  nextStep.objectives == null ||
                                  nextStep.objectives.Length == 0;

            if (nextNeedsPanel)
            {
                tutorialUI.HidePanel();
                yield return new WaitForSecondsRealtime(
                    CurrentStep.delayBeforeNextStep);
            }
            else
            {
                yield return new WaitForSecondsRealtime(
                    CurrentStep.delayBeforeNextStep);
            }
        }

        NextStep();
    }

    // ==============================
    // Helper — Cutscene & Dialog
    // ==============================

    /// <summary>
    /// Putar cutscene dari step jika ada.
    /// Jika CutscenePlayer tidak ada di scene, warning dan skip.
    /// </summary>
    private IEnumerator PlayCutsceneIfAny(TutorialStep step)
    {
        if (step.cutsceneClip == null) yield break;

        if (CutscenePlayer.Instance == null)
        {
            Debug.LogWarning("[TutorialManager] cutsceneClip diisi tapi " +
                             "CutscenePlayer tidak ada di scene! " +
                             "Tambahkan GameObject CutscenePlayer ke scene.");
            yield break;
        }

        // Sembunyikan UI tutorial selama cutscene berjalan
        tutorialUI.HidePanel();

        yield return StartCoroutine(
            CutscenePlayer.Instance.PlayCutscene(step.cutsceneClip));
    }

    /// <summary>
    /// Putar dialog dari step jika ada.
    /// Coroutine selesai saat dialog selesai.
    /// </summary>
    private IEnumerator PlayDialogueIfAny(TutorialStep step)
    {
        if (step.completionDialogue == null) yield break;

        if (DialogueManager.Instance == null)
        {
            Debug.LogWarning("[TutorialManager] completionDialogue diisi tapi " +
                             "DialogueManager tidak ada di scene!");
            yield break;
        }

        // Pastikan game tidak pause saat dialog
        Time.timeScale = 1f;

        DialogueManager.Instance.StartDialogue(step.completionDialogue);

        yield return new WaitUntil(() =>
            DialogueManager.Instance != null &&
            !DialogueManager.Instance.IsDialogueActive);
    }

    // ==============================
    // Navigation
    // ==============================

    private void NextStep()
    {
        currentStepIndex++;
        ShowStep(currentStepIndex);
    }

    // ==============================
    // Tutorial selesai
    // ==============================

    private void CompleteTutorial()
    {
        isTutorialActive = false;
        Time.timeScale = 1f;
        playerHealth?.SetInvincible(false);
        tutorialUI.HidePanel();

        if (showResultOnComplete)
            StartCoroutine(ShowResultSequence());
        else
            Debug.Log("Semua step selesai. " +
                      "Menunggu aksi dari BossCinematic/Sistem Lain.");
    }

    private IEnumerator ShowResultSequence()
    {
        yield return new WaitForSecondsRealtime(1f);
        GameManager.Instance?.CompleteCurrentLevel();
        GameManager.Instance?.EndSession("Tutorial Selesai");

        ResultUI.Instance?.Show(new ResultConfig
        {
            title = "Tutorial Selesai!",
            continueButtonText = "Mulai Game",
            nextSceneName = tutorialData.nextSceneName,
            showRetry = true,
            showContinue = true
        });
    }

    // ==============================
    // Util publik
    // ==============================

    public void StartObjectiveDirectly()
    {
        if (currentStepIndex >= tutorialData.steps.Length) return;

        TutorialStep step = CurrentStep;
        bool hasObjectives = step.objectives != null &&
                             step.objectives.Length > 0;
        if (!hasObjectives) return;

        isWaitingObjective = true;
        Time.timeScale = 1f;

        var over = stepOverride?.GetOverride(step);
        if (over != null && over.objectsToActivate != null)
            foreach (var obj in over.objectsToActivate)
                if (obj != null) obj.SetActive(true);

        tutorialUI.ShowObjectives(step.objectives);
    }
}