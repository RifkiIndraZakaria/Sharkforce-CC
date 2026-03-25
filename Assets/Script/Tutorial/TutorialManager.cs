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

    [SerializeField] private LevelData thisTutorialLevel;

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

    // Shortcut ke objectives step saat ini
    private ObjectiveData[] CurrentObjectives =>
        CurrentStep.objectives;

    private void Awake() { Instance = this; }

    private void Start()
    {
        if (thisTutorialLevel != null)
            GameManager.Instance?.SetCurrentLevel(thisTutorialLevel);
 

        playerMovement = FindAnyObjectByType<PlayerFollowMouse>();
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        StartTutorial();
    }

    public void StartTutorial()
    {
        if (tutorialData == null ||
            tutorialData.steps.Length == 0) return;

        isTutorialActive = true;
        currentStepIndex = 0;
        ShowStep(currentStepIndex);
    }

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

        // Kalau waitForInput = false dan ada objectives
        // langsung tampilkan objective tanpa pause game
        if (!step.waitForInput && step.objectives != null
            && step.objectives.Length > 0)
        {
            // Tidak pause game
            Time.timeScale = 1f;
            isTutorialActive = true;
            isWaitingObjective = true;

            // Aktifkan objects dari StepOverride
            var over = stepOverride?.GetOverride(step);
            if (over != null && over.objectsToActivate != null)
                foreach (var obj in over.objectsToActivate)
                    if (obj != null) obj.SetActive(true);

            // Langsung tampilkan objective panel
            tutorialUI.ShowObjectivesOnly(step.objectives);
            return;
        }

        // Normal — pause game dan tampilkan panel lengkap
        Time.timeScale = 0f;
        tutorialUI.ShowStep(step);
    }

    public void OnPlayerConfirm()
    {
        // Guard — pastikan tutorial masih aktif dan index valid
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
                // isTutorialActive = false; // <-- HAPUS BARIS INI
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

    private IEnumerator TriggerBossWithDelay()
    {
        Debug.Log("TriggerBossWithDelay dimulai");
        yield return new WaitForSecondsRealtime(0.5f);

        if (BossCinematic.Instance != null)
        {
            Debug.Log("Memanggil BossCinematic.PlayIntro()");
            // Gunakan 'yield return' agar sistem menunggu intro selesai!
            yield return StartCoroutine(BossCinematic.Instance.PlayIntro());
        }
        else
        {
            BossManager.Instance?.StartBattle();
        }

        // BARU DI SINI KITA LANJUTKAN KE STEP OBJECTIVE
        NextStep();
    }

    private void Update()
    {
        if (!isWaitingObjective || isCompleting) return;
        if (CurrentObjectives == null) return;

        // Cek objective Move setiap frame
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
    // Report methods — dipanggil dari script lain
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
            break; // satu laporan = satu objective
        }
    }

    private void IncrementObjective(ObjectiveData obj)
    {
        obj.currentCount++;

        // Update UI untuk objective ini saja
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
            ? CurrentObjectives.All(o => o.IsCompleted)   // semua harus selesai
            : CurrentObjectives.Any(o => o.IsCompleted);  // cukup satu

        if (allDone)
            StartCoroutine(CompleteStep());
    }

    private IEnumerator CompleteStep()
    {
        isCompleting = true;
        isWaitingObjective = false;

        SoundManager.Instance?.PlaySFX(CurrentStep.completionSound);
        tutorialUI.ShowAllObjectivesComplete();

        if (CurrentObjectives != null && CurrentObjectives.Length > 0)
            GameManager.Instance?.CompleteObjective(
                CurrentStep.objectiveScoreReward);

        yield return new WaitForSecondsRealtime(
            CurrentStep.completionDelay);

        // Cek boss step dulu
        bool isBossStep = CurrentObjectives != null &&
                          CurrentObjectives.Any(o =>
                              o.targetTag == "BossDefeated");
        if (isBossStep)
        {
            tutorialUI.HidePanel();
            isCompleting = false;
            yield break;
        }

        if (CurrentStep.triggerBossOnComplete)
        {
            Debug.Log("CompleteStep — triggerBossOnComplete!");
            // isTutorialActive = false; // <-- HAPUS BARIS INI
            Time.timeScale = 1f;
            playerHealth?.SetInvincible(false);
            tutorialUI.HidePanel();

            yield return new WaitForSecondsRealtime(0.5f);

            if (BossCinematic.Instance != null)
                yield return StartCoroutine(BossCinematic.Instance.PlayIntro());
            else
                BossManager.Instance?.StartBattle();

            // LANJUTKAN KE STEP OBJECTIVE SETELAH BOSS MUNCUL
            NextStep();
            yield break;
        }

        bool isLastStep = currentStepIndex >=
                          tutorialData.steps.Length - 1;

        if (!isLastStep)
        {
            tutorialUI.HidePanel();
            yield return new WaitForSecondsRealtime(
                CurrentStep.delayBeforeNextStep);
        }

        NextStep();
    }

    private void NextStep()
    {
        currentStepIndex++;
        ShowStep(currentStepIndex);
    }

    private void CompleteTutorial()
    {
        isTutorialActive = false;
        Time.timeScale = 1f;
        playerHealth?.SetInvincible(false);
        tutorialUI.HidePanel();

        // Cek sakelarnya di sini
        if (showResultOnComplete)
        {
            StartCoroutine(ShowResultSequence());
        }
        else
        {
            // Jika false, script diam saja dan membiarkan BossCinematic 
            // atau GameManager yang memunculkan layar Result.
            Debug.Log("Semua objective selesai. Menunggu aksi dari BossCinematic/Sistem Lain.");
        }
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

    // Method baru — mulai objective langsung tanpa pause game
    public void StartObjectiveDirectly()
    {
        if (currentStepIndex >= tutorialData.steps.Length) return;

        TutorialStep step = CurrentStep;
        bool hasObjectives = step.objectives != null &&
                             step.objectives.Length > 0;

        if (!hasObjectives) return;

        isWaitingObjective = true;
        Time.timeScale = 1f; // pastikan game tidak pause

        // Aktifkan objects dari StepOverride kalau ada
        var over = stepOverride?.GetOverride(step);
        if (over != null && over.objectsToActivate != null)
            foreach (var obj in over.objectsToActivate)
                if (obj != null) obj.SetActive(true);

        // Tampilkan objective panel
        tutorialUI.ShowObjectives(step.objectives);
    }

    public void ReportCustomObjective(string objectiveId)
    {
        if (!isWaitingObjective) return;
        ReportObjective(TutorialObjectiveType.Custom, objectiveId);
    }

}