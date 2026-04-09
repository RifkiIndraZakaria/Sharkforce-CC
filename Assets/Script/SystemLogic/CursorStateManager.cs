using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;


[DefaultExecutionOrder(-50)]
public class CursorStateManager : MonoBehaviour
{
    private PauseMenuUI pauseMenuUI;
    private GameOverUI gameOverUI;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        RefreshSceneReferences();
        ApplyCursorState();
    }

    private void Update()
    {
        ApplyCursorState();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            ApplyCursorState();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneReferences();
        ApplyCursorState();
    }

    private void RefreshSceneReferences()
    {
        pauseMenuUI = FindAnyObjectByType<PauseMenuUI>();
        gameOverUI = FindAnyObjectByType<GameOverUI>();
    }

    private void ApplyCursorState()
    {
        bool isGameplayScene = IsGameplayScene();

        if (!isGameplayScene)
        {
            SetCursorState(CursorLockMode.None, true);
            return;
        }

        if (ShouldShowCursorInGameplay())
        {
            SetCursorState(CursorLockMode.Confined, true);
            return;
        }

        SetCursorState(CursorLockMode.Confined, false);
    }

    private bool IsGameplayScene()
    {
        if (GameManager.Instance == null)
            return false;

        switch (GameManager.Instance.GetCurrentSceneType())
        {
            case GameManager.SceneType.LevelTutorial:
            case GameManager.SceneType.Level1:
            case GameManager.SceneType.Level2:
                return true;
            default:
                return false;
        }
    }

    private bool ShouldShowCursorInGameplay()
    {
        if (IsAltHeld())
            return true;

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            return true;

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
            return true;

        if (pauseMenuUI == null)
            pauseMenuUI = FindAnyObjectByType<PauseMenuUI>();

        if (pauseMenuUI != null && pauseMenuUI.IsPaused)
            return true;

        if (ResultUI.Instance != null && ResultUI.Instance.IsShowing)
            return true;

        if (gameOverUI == null)
            gameOverUI = FindAnyObjectByType<GameOverUI>();

        if (gameOverUI != null && gameOverUI.IsShowing)
            return true;

        return false;
    }

    private static bool IsAltHeld()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        return keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
    }

    private static void SetCursorState(CursorLockMode lockMode, bool isVisible)
    {
        if (Cursor.lockState != lockMode)
            Cursor.lockState = lockMode;

        if (Cursor.visible != isVisible)
            Cursor.visible = isVisible;
    }
}
