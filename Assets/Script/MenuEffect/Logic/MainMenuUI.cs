using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;
using System.Linq;

public class MainMenuUI : MonoBehaviour
{
    [Header("Tombol")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button archiveButton;
    [SerializeField] private Button optionButton;
    [SerializeField] private Button creditButton;
    [SerializeField] private Button quitButton;

    [Header("Scene")]
    [SerializeField] private string gameScene = "LevelTutorial";
    [SerializeField] private string archiveScene = "Archive";
    [SerializeField] private string optionScene = "Option";
    [SerializeField] private string creditScene = "Credit";

    [Header("Transition Text")]
    [SerializeField] private string startTransitionText = "Tutorial";
    [SerializeField] private string startSubTransitionText = "";
    [SerializeField] private string archiveTransitionText = "Archive";
    [SerializeField] private string archiveSubTransitionText = "";
    [SerializeField] private string optionTransitionText = "Options";
    [SerializeField] private string optionSubTransitionText = "";
    [SerializeField] private string creditTransitionText = "Credits";
    [SerializeField] private string creditSubTransitionText = "";

    [Header("Transisi")]
    [SerializeField] private float transitionDuration = 0.5f;
    [SerializeField] private CanvasGroup canvasGroup;

    private void Start()
    {
        startButton.Select();

        // Fade in saat scene dimuat
        StartCoroutine(FadeIn());
    }

    // ========================
    // Tombol utama
    // ========================

    public void OnStart()
    {
        OpenScene(gameScene, startTransitionText, startSubTransitionText);
    }

    public void OnArchive()
    {
        OpenScene(archiveScene, archiveTransitionText, archiveSubTransitionText);
    }

    public void OnOption()
    {
        OpenScene(optionScene, optionTransitionText, optionSubTransitionText);
    }

    public void OnCredit()
    {
        OpenScene(creditScene, creditTransitionText, creditSubTransitionText);
    }

    public void OnQuit()
    {
        StartCoroutine(QuitGame());
    }

    // ========================
    // Transisi scene
    // ========================

    private void OpenScene(string sceneName, string transitionText = "", string subTransitionText = "")
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return;

        if (Transition.Instance != null)
        {
            Transition.Instance.TransitionToScene(sceneName, transitionText, subTransitionText);
            return;
        }

        StartCoroutine(TransitionToScene(sceneName));
    }

    private IEnumerator TransitionToScene(string sceneName)
    {
        // Fade out sebelum pindah scene
        yield return StartCoroutine(FadeOut());
        GameManager.Instance?.LoadScene(sceneName);
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        canvasGroup.alpha = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f,
                                 elapsed / transitionDuration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    private IEnumerator FadeOut()
    {
        float elapsed = 0f;
        canvasGroup.alpha = 1f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f,
                                 elapsed / transitionDuration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
    }

    private IEnumerator QuitGame()
    {
        yield return StartCoroutine(FadeOut());

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }
}
