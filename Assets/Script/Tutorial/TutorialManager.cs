using UnityEngine;
using System.Collections;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("Data")]
    [SerializeField] private TutorialData tutorialData;

    [Header("References")]
    [SerializeField] private TutorialUI tutorialUI;
    [SerializeField] private TutorialStepOverride stepOverride; // tambahkan

    private int currentStepIndex = 0;
    private int currentCount = 0;
    private bool isWaitingObjective = false;
    private bool isTutorialActive = false;
    private Vector2 playerStartPosition;
    private PlayerFollowMouse playerMovement;
    private PlayerHealth playerHealth;

    public bool IsTutorialActive => isTutorialActive;
    private TutorialStep CurrentStep =>
        tutorialData.steps[currentStepIndex];

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Cache referensi player sekali saja
        playerMovement = FindAnyObjectByType<PlayerFollowMouse>();
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        StartTutorial();
    }

    public void StartTutorial()
    {
        if (tutorialData == null || tutorialData.steps.Length == 0) return;

        isTutorialActive = true;
        currentStepIndex = 0;
        ShowStep(currentStepIndex);
    }

    private void ShowStep(int index)
    {
        // Cek dulu sebelum melakukan apapun
        if (index >= tutorialData.steps.Length)
        {
            CompleteTutorial();
            return; // ← return langsung, tidak lanjut ke bawah
        }

        TutorialStep step = tutorialData.steps[index];
        currentCount = 0;
        isWaitingObjective = false;

        playerHealth?.SetInvincible(step.playerInvincible);

        // Tutup pause kalau sedang terbuka
        PauseMenuUI pauseMenu = FindAnyObjectByType<PauseMenuUI>();
        if (pauseMenu != null && pauseMenu.IsPaused)
            pauseMenu.Resume();

        Time.timeScale = 0f;
        tutorialUI.ShowStep(step);

        if (playerMovement != null)
            playerStartPosition = playerMovement.transform.position;
    }

    // Dipanggil dari TutorialUI saat player klik lanjut
    public void OnPlayerConfirm()
    {
        TutorialStep step = CurrentStep;

        if (step.objectiveType == TutorialObjectiveType.None)
        {
            NextStep();
            return;
        }

        if (!isWaitingObjective)
        {
            isWaitingObjective = true;
            Time.timeScale = 1f;

            // Ambil override untuk step ini
            var over = stepOverride?.GetOverride(step);
            if (over != null && over.objectsToActivate != null)
            {
                foreach (var obj in over.objectsToActivate)
                    if (obj != null) obj.SetActive(true);
            }

            tutorialUI.ShowObjective(step.objectiveDescription,
                                     step.requiredCount);
        }
    }

    // ==============================
    // Objective completion methods
    // dipanggil dari script lain
    // ==============================

    public void ReportDash()
    {
        if (!IsCurrentObjective(TutorialObjectiveType.Dash)) return;
        IncrementCount();
    }

    public void ReportDestroyObject(string tag)
    {
        if (!IsCurrentObjective(TutorialObjectiveType.DestroyObject)) return;
        if (!string.IsNullOrEmpty(CurrentStep.targetTag) &&
            CurrentStep.targetTag != tag) return;
        IncrementCount();
    }

    public void ReportCollectItem(string tag)
    {
        if (!IsCurrentObjective(TutorialObjectiveType.CollectItem)) return;
        if (!string.IsNullOrEmpty(CurrentStep.targetTag) &&
            CurrentStep.targetTag != tag) return;
        IncrementCount();
    }

    public void ReportEnterWater()
    {
        if (!IsCurrentObjective(TutorialObjectiveType.EnterWater)) return;
        IncrementCount();
    }

    public void ReportCustomObjective(string objectiveId)
    {
        if (!IsCurrentObjective(TutorialObjectiveType.Custom)) return;
        if (CurrentStep.targetTag != objectiveId) return;
        IncrementCount();
    }

    private void Update()
    {
        if (!isWaitingObjective) return;
        if (!IsCurrentObjective(TutorialObjectiveType.Move)) return;
        if (playerMovement == null) return;

        Vector2 moved = (Vector2)playerMovement.transform.position
                        - playerStartPosition;
        float dot = Vector2.Dot(moved.normalized,
                        CurrentStep.moveDirection.normalized);

        if (dot > 0.5f && moved.magnitude >= CurrentStep.moveDistance)
            IncrementCount();
    }

    private void IncrementCount()
    {
        currentCount++;
        tutorialUI.UpdateObjectiveProgress(currentCount,
                                           CurrentStep.requiredCount);

        if (currentCount >= CurrentStep.requiredCount)
            StartCoroutine(CompleteStep());
    }

    private IEnumerator CompleteStep()
    {
        isWaitingObjective = false;

        SoundManager.Instance?.PlaySFX(CurrentStep.completionSound);

        // Cek apakah ini step terakhir
        bool isLastStep = currentStepIndex >= tutorialData.steps.Length - 1;

        if (!isLastStep)
            tutorialUI.ShowObjectiveComplete();

        if (CurrentStep.objectiveType != TutorialObjectiveType.None)
            GameManager.Instance?.CompleteObjective(
                CurrentStep.objectiveScoreReward);

        yield return new WaitForSecondsRealtime(CurrentStep.completionDelay);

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

    private bool IsCurrentObjective(TutorialObjectiveType type)
    {
        return isTutorialActive &&
               isWaitingObjective &&
               CurrentStep.objectiveType == type;
    }

    private void CompleteTutorial()
    {
        isTutorialActive = false;
        Time.timeScale = 1f;

        playerHealth?.SetInvincible(false);
        tutorialUI.HidePanel();

        if (tutorialData.showResult)
            StartCoroutine(ShowResultSequence());
        else if (!string.IsNullOrEmpty(tutorialData.nextSceneName))
            Transition.Instance?.TransitionToScene(tutorialData.nextSceneName);
    }

    private IEnumerator ShowResultSequence()
    {
        yield return new WaitForSecondsRealtime(1f);

        // Catat tutorial selesai
        GameManager.Instance?.CompleteCurrentLevel();
        GameManager.Instance?.EndSession("Tutorial Selesai");

        // Cukup satu baris — ResultUI yang mengurus tampilannya
        ResultUI.Instance?.Show(new ResultConfig
        {
            title = "Tutorial Selesai!",
            continueButtonText = "Next",
            nextSceneName = tutorialData.nextSceneName,
            showRetry = true,
            showContinue = true
        });
    }
}