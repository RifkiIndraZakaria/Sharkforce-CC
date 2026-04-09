using System.Collections;
using System.Linq;
using UnityEngine;

public partial class TutorialManager
{
    private TutorialFocusOverride focusOverride;

    private bool HasObjectives(TutorialStep step)
    {
        return step?.objectives != null && step.objectives.Length > 0;
    }

    private bool ShouldStartObjectivesImmediately(TutorialStep step)
    {
        return step != null && !step.waitForInput && HasObjectives(step);
    }

    private void PrepareStep(TutorialStep step)
    {
        isWaitingObjective = false;
        isCompleting = false;
        ObjectiveManager.Instance?.ClearObjectives();

        // --- UBAH BAGIAN INI ---
        if (!step.isMenuTutorial)
        {
            playerHealth?.SetInvincible(step.playerInvincible);
            ResumePauseMenuIfNeeded();
            CachePlayerStartPosition();
        }
        // -----------------------

        stepOverride?.ApplyOverride(step);
        ApplyStepFocus(step);
    }

    private void StartObjectivePhase(TutorialStep step, bool objectiveOnlyMode)
    {
        isWaitingObjective = true;
        isTutorialActive = true;
        Time.timeScale = 1f;

        ActivateStepOverrideObjects(step);

        ObjectiveManager objectiveManager = ObjectiveManager.Instance;
        if (objectiveManager == null)
        {
            isWaitingObjective = false;
            Debug.LogError("[TutorialManager] ObjectiveManager tidak ditemukan.");
            return;
        }

        objectiveManager.BeginSession(
            step.objectives,
            step.requireAllObjectives,
            new ObjectiveContext(playerMovement, playerHealth, playerStartPosition)
        );

        if (objectiveOnlyMode)
            tutorialUI.ShowObjectivesOnly(objectiveManager.ActiveObjectives);
        else
            tutorialUI.ShowObjectives(objectiveManager.ActiveObjectives);
    }

    private void ActivateStepOverrideObjects(TutorialStep step)
    {
        var overrideData = stepOverride?.GetOverride(step);
        if (overrideData?.objectsToActivate == null)
            return;

        foreach (var obj in overrideData.objectsToActivate)
        {
            if (obj != null)
                obj.SetActive(true);
        }
    }

    private void ResumePauseMenuIfNeeded()
    {
        PauseMenuUI pauseMenu = FindAnyObjectByType<PauseMenuUI>();
        if (pauseMenu != null && pauseMenu.IsPaused)
            pauseMenu.Resume();
    }

    private void CachePlayerStartPosition()
    {
        if (playerMovement != null)
            playerStartPosition = playerMovement.transform.position;
    }

    private bool IsBossCompletionStep()
    {
        return CurrentStep.objectives != null &&
               CurrentStep.objectives.Any(o =>
                   o.objectiveId == "BossDefeated" ||
                   o.targetTag == "BossDefeated");
    }

    private IEnumerator PlayBossIntroSequence()
    {
        if (BossCinematic.Instance != null)
            yield return StartCoroutine(BossCinematic.Instance.PlayIntro());
        else
            BossManager.Instance?.StartBattle();
    }

    private void ApplyStepFocus(TutorialStep step)
    {
        if (tutorialUI == null) return;

        if (focusOverride == null)
            focusOverride = FindAnyObjectByType<TutorialFocusOverride>();

        if (focusOverride != null &&
            focusOverride.TryGetFocus(step, out RectTransform focusTarget, out Vector2 padding))
        {
            // Panggil Spotlight SETELAH atau BERSAMAAN dengan panel muncul
            tutorialUI.SetSpotlight(focusTarget, padding);
        }
        else
        {
            tutorialUI.ClearSpotlight();
        }
    }
}
