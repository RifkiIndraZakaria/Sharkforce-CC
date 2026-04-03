using UnityEngine;
using System.Collections;

public partial class TutorialManager : MonoBehaviour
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

        if (tutorialData.isOneTimeOnly && !string.IsNullOrEmpty(tutorialData.tutorialId))
        {
            string flagKey = "TUT_DONE_" + tutorialData.tutorialId;
            if (SaveSystem.GetBoolFlag(flagKey))
            {
                Debug.Log($"[Tutorial] {tutorialData.tutorialId} sudah pernah diselesaikan. Skip.");
                return; // Batalkan proses mulai tutorial
            }
        }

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
        PrepareStep(step);

        if (ShouldStartObjectivesImmediately(step))
        {
            StartObjectivePhase(step, objectiveOnlyMode: true);
            return;
        }

        // --- UBAH BAGIAN INI ---
        if (step.pauseGame)
            Time.timeScale = 0f;
        else
            Time.timeScale = 1f;
        // -----------------------

        ApplyStepFocus(step);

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

        bool hasObjectives = HasObjectives(step);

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
            StartObjectivePhase(step, objectiveOnlyMode: false);
        }
    }

    // ==============================
    // Boss trigger
    // ==============================

    private IEnumerator TriggerBossWithDelay()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        yield return StartCoroutine(PlayBossIntroSequence());
        NextStep();
    }

    // ==============================
    // Update — cek objective berbasis frame
    // ==============================

    private void Update()
    {
        if (!isWaitingObjective || isCompleting) return;
        if (CurrentObjectives == null) return;

        foreach (var obj in CurrentObjectives)
        {
            if (obj.IsCompleted) continue;

            switch (obj.objectiveType)
            {
                // ── Move: gerak ke arah tertentu ──────────────────
                case TutorialObjectiveType.Move:
                    CheckMoveObjective(obj);
                    break;

                // ── ReachPosition: dekati Transform target ─────────
                case TutorialObjectiveType.ReachPosition:
                    CheckReachPositionObjective(obj);
                    break;

                // ── SurviveTime: bertahan selama N detik ───────────
                case TutorialObjectiveType.SurviveTime:
                    CheckSurviveTimeObjective(obj);
                    break;
            }
        }

        CheckAllObjectivesComplete();
    }

    // ── Move ──────────────────────────────────────────────────────
    private void CheckMoveObjective(ObjectiveData obj)
    {
        if (playerMovement == null) return;

        Vector2 moved = (Vector2)playerMovement.transform.position
                        - playerStartPosition;
        float dot = Vector2.Dot(moved.normalized,
                        obj.moveDirection.normalized);

        if (dot > 0.5f && moved.magnitude >= obj.moveDistance)
            IncrementObjective(obj);
    }

    // ── ReachPosition ─────────────────────────────────────────────
    private void CheckReachPositionObjective(ObjectiveData obj)
    {
        if (playerMovement == null) return;
        if (obj.targetPosition == null)
        {
            Debug.LogWarning($"[TutorialManager] Objective '{obj.objectiveDescription}' " +
                             "tipe ReachPosition tapi targetPosition belum di-assign!");
            return;
        }

        float dist = Vector2.Distance(
            (Vector2)playerMovement.transform.position,
            (Vector2)obj.targetPosition.position);

        if (dist <= obj.reachRadius)
            IncrementObjective(obj);
    }

    // ── SurviveTime ───────────────────────────────────────────────
    private void CheckSurviveTimeObjective(ObjectiveData obj)
    {
        if (playerHealth != null && playerHealth.IsDead)
        {
            obj.surviveTimer = 0f;
            tutorialUI.UpdateSurviveProgress(obj, 0,
                Mathf.RoundToInt(obj.surviveSeconds)); // ← BENAR
            return;
        }

        obj.surviveTimer += Time.deltaTime;
        // Update progress bar dengan nilai detik, bukan count
        int secondsLeft = Mathf.CeilToInt(
            obj.surviveSeconds - obj.surviveTimer);
        tutorialUI.UpdateSurviveProgress(obj,
            Mathf.RoundToInt(obj.surviveTimer),
            Mathf.RoundToInt(obj.surviveSeconds));

        if (obj.surviveTimer >= obj.surviveSeconds)
            IncrementObjective(obj);
    }

    // ==============================
    // Report methods — dipanggil dari script lain
    // ==============================

    // ── Dash ──────────────────────────────────────────────────────
    public void ReportDash()
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.Dash, "", "");
    }

    // ── DestroyByTag (sistem lama, tetap kompatibel) ──────────────
    public void ReportDestroyObject(string tag)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.DestroyByTag, tag, "");
    }

    // ── DestroyObject by ID (BARU) ────────────────────────────────
    // Dipanggil oleh ObjectiveTarget.OnDestroy()
    public void ReportDestroyById(string id)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.DestroyObject, "", id);
    }

    // ── CollectItem ───────────────────────────────────────────────
    public void ReportCollectItem(string tag)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.CollectItem, tag, "");
    }

    // ── EnterWater ────────────────────────────────────────────────
    public void ReportEnterWater()
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.EnterWater, "", "");
    }

    // ── EnterZone by ID (BARU) ────────────────────────────────────
    // Dipanggil oleh ObjectiveTarget.OnTriggerEnter2D()
    public void ReportEnterZone(string id)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.EnterZone, "", id);
    }

    // ── Custom ────────────────────────────────────────────────────
    public void ReportCustomObjective(string id)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.Custom, "", id);
    }

    // ── Core matching logic ───────────────────────────────────────
    /// <summary>
    /// Cocokkan laporan dengan objective yang belum selesai.
    /// Matching priority:
    ///   1. objectiveType harus sama
    ///   2. Jika tipe pakai tag → targetTag harus cocok
    ///   3. Jika tipe pakai id  → objectiveId harus cocok
    /// </summary>
    private void ReportObjective(TutorialObjectiveType type,
                                  string tag, string id)
    {
        if (CurrentObjectives == null) return;

        foreach (var obj in CurrentObjectives)
        {
            if (obj.IsCompleted) continue;
            if (obj.objectiveType != type) continue;

            // Cocokkan tag jika relevan
            if (!string.IsNullOrEmpty(obj.targetTag) &&
                obj.targetTag != tag) continue;

            // Cocokkan id jika relevan
            if (!string.IsNullOrEmpty(obj.objectiveId) &&
                obj.objectiveId != id) continue;

            IncrementObjective(obj);
            break; // satu laporan = satu objective
        }
    }

    // ==============================
    // Increment & Check
    // ==============================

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

        if (AreCurrentObjectivesComplete())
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

        if (IsBossCompletionStep())
        {
            yield return StartCoroutine(PlayCutsceneIfAny(CurrentStep));
            yield return StartCoroutine(PlayDialogueIfAny(CurrentStep));
            tutorialUI.HidePanel();
            isCompleting = false;
            yield break;
        }

        if (CurrentStep.triggerBossOnComplete)
        {
            Time.timeScale = 1f;
            playerHealth?.SetInvincible(false);
            tutorialUI.HidePanel();

            yield return new WaitForSecondsRealtime(0.5f);
            yield return StartCoroutine(PlayBossIntroSequence());
            NextStep();
            yield break;
        }

        yield return StartCoroutine(PlayCutsceneIfAny(CurrentStep));
        yield return StartCoroutine(PlayDialogueIfAny(CurrentStep));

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
    // Cutscene & Dialog helpers
    // ==============================

    private IEnumerator PlayCutsceneIfAny(TutorialStep step)
    {
        if (step.cutsceneClip == null) yield break;
        if (CutscenePlayer.Instance == null)
        {
            Debug.LogWarning("[TutorialManager] cutsceneClip ada tapi " +
                             "CutscenePlayer tidak ada di scene!");
            yield break;
        }
        tutorialUI?.ClearSpotlight();
        tutorialUI.HidePanel();
        yield return StartCoroutine(
            CutscenePlayer.Instance.PlayCutscene(step.cutsceneClip));
    }

    private IEnumerator PlayDialogueIfAny(TutorialStep step)
    {
        if (step.completionDialogue == null) yield break;
        if (DialogueManager.Instance == null)
        {
            Debug.LogWarning("[TutorialManager] completionDialogue ada tapi " +
                             "DialogueManager tidak ada di scene!");
            yield break;
        }
        tutorialUI?.ClearSpotlight();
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
        tutorialUI?.ClearSpotlight();
        tutorialUI.HidePanel();

        if (tutorialData != null && tutorialData.isOneTimeOnly && !string.IsNullOrEmpty(tutorialData.tutorialId))
        {
            string flagKey = "TUT_DONE_" + tutorialData.tutorialId;
            SaveSystem.SetBoolFlag(flagKey, true);
        }

        if (showResultOnComplete)
            StartCoroutine(ShowResultSequence());
        else
            Debug.Log("Semua step selesai. Menunggu sistem lain.");
    }

    private IEnumerator ShowResultSequence()
    {
        yield return new WaitForSecondsRealtime(1f);

        GameManager.Instance?.CompleteCurrentLevel();
        GameManager.Instance?.EndSession("Tutorial Selesai");

        // --- PERBAIKAN DI SINI ---
        // Gunakan pengecekan != null standar Unity, BUKAN operator ?.
        if (ResultUI.Instance != null)
        {
            ResultUI.Instance.Show(new ResultConfig
            {
                title = "Tutorial Selesai!",
                continueButtonText = "Mulai Game",
                nextSceneName = tutorialData.nextSceneName,
                showRetry = true,
                showContinue = true
            });
        }
        else
        {
            Debug.Log("[TutorialManager] ResultUI tidak ada di scene ini. Mengabaikan panel Result.");

            // Opsional: Jika Anda ingin tutorial tetap otomatis pindah scene 
            // walau tanpa panel Result, uncomment 2 baris di bawah ini:
            // if (tutorialData != null && !string.IsNullOrEmpty(tutorialData.nextSceneName))
            //     GameManager.Instance?.LoadScene(tutorialData.nextSceneName);
        }
    }

    // ==============================
    // Util publik
    // ==============================

    public void StartObjectiveDirectly()
    {
        if (currentStepIndex >= tutorialData.steps.Length) return;

        TutorialStep step = CurrentStep;
        bool hasObjectives = HasObjectives(step);
        if (!hasObjectives) return;

        StartObjectivePhase(step, objectiveOnlyMode: false);
    }
}
