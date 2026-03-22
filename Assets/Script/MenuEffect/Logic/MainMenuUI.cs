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
    [SerializeField] private string optionScene = "Option";  // tambahkan
    [SerializeField] private string creditScene = "Credit";  // tambahkan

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
        StartCoroutine(TransitionToScene(gameScene));
    }

    public void OnArchive()
    {
        StartCoroutine(TransitionToScene(archiveScene));
    }

    public void OnOption()
    {
        StartCoroutine(TransitionToScene(optionScene));
    }

    public void OnCredit()
    {
        StartCoroutine(TransitionToScene(creditScene));
    }

    public void OnQuit()
    {
        StartCoroutine(QuitGame());
    }

    // ========================
    // Transisi scene
    // ========================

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
