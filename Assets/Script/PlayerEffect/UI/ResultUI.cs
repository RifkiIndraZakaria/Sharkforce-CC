using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class ResultUI : MonoBehaviour
{
    public bool IsShowing { get; private set; }
    public static ResultUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform cardPanel;

    [Header("Title")]
    [SerializeField] private TMP_Text titleText;

    [Header("Stats")]
    [SerializeField] private TMP_Text lifeTimeText;
    [SerializeField] private TMP_Text trashText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text coinText;

    [Header("Tombol")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueButtonText;

    [Header("Animasi")]
    [SerializeField] private float fadeInDuration = 0.8f;
    [SerializeField] private float cardSlideDuration = 0.6f;
    [SerializeField] private float countUpDuration = 1.5f;
    [SerializeField] private float delayBeforeShow = 0.5f;
    [SerializeField] private float slideStartOffsetY = -300f;

    private Vector2 cardOriginalPosition;
    private bool isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        cardOriginalPosition = cardPanel.anchoredPosition;
        cardPanel.anchoredPosition = new Vector2(
            cardOriginalPosition.x,
            cardOriginalPosition.y + slideStartOffsetY
        );

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    // ==============================
    // Public — dipanggil dari luar
    // ==============================

    // Tampilkan result dengan konfigurasi fleksibel
    public void Show(ResultConfig config)
    {
        currentConfig = config;

        // Pause game saat result muncul
        Time.timeScale = 0f;

        // Nonaktifkan player supaya tidak bisa mati
        PlayerHealth playerHealth = FindAnyObjectByType<PlayerHealth>();
        playerHealth?.SetInvincible(true);

        StartCoroutine(ShowSequence(config));
    }

    // ==============================
    // Coroutines
    // ==============================

    private IEnumerator ShowSequence(ResultConfig config)
    {
        IsShowing = true; // ← set true saat mulai tampil

        yield return new WaitForSecondsRealtime(delayBeforeShow);

        // Set judul dan tombol
        titleText.text = config.title;
        continueButtonText.text = config.continueButtonText;

        // Setup tombol
        retryButton.gameObject.SetActive(config.showRetry);
        continueButton.gameObject.SetActive(config.showContinue);

        // Set data awal ke 0
        ResetStats();

        // Fade in background
        StartCoroutine(FadeInBackground());

        // Slide in card
        yield return StartCoroutine(SlideInCard());

        // Count up stats
        yield return StartCoroutine(CountUpStats());

        // Aktifkan tombol
        retryButton.interactable = true;
        continueButton.interactable = true;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    private void ResetStats()
    {
        lifeTimeText.text = "00:00";
        trashText.text = "0";
        objectiveText.text = "0";
        scoreText.text = "0";
        coinText.text = "0";
    }

    private IEnumerator CountUpStats()
    {
        var data = GameManager.Instance?.Data;
        if (data == null) yield break;

        float elapsed = 0f;
        float targetTime = data.lifeTime;
        int targetTrash = data.trashCollected;
        int targetObjective = data.objectiveCompleted;
        int targetScore = data.totalScore;
        int targetCoin = data.coin;

        while (elapsed < countUpDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / countUpDuration);
            float e = 1f - Mathf.Pow(1f - t, 3f);

            float currentTime = Mathf.Lerp(0f, targetTime, e);
            int minutes = Mathf.FloorToInt(currentTime / 60f);
            int seconds = Mathf.FloorToInt(currentTime % 60f);

            lifeTimeText.text = $"{minutes:00}:{seconds:00}";
            trashText.text = Mathf.FloorToInt(
                                 Mathf.Lerp(0, targetTrash, e)).ToString();
            objectiveText.text = Mathf.FloorToInt(
                                 Mathf.Lerp(0, targetObjective, e)).ToString();
            scoreText.text = Mathf.FloorToInt(
                                 Mathf.Lerp(0, targetScore, e)).ToString();
            coinText.text = Mathf.FloorToInt(
                                 Mathf.Lerp(0, targetCoin, e)).ToString();

            yield return null;
        }

        lifeTimeText.text = data.GetFormattedLifeTime();
        trashText.text = targetTrash.ToString();
        objectiveText.text = targetObjective.ToString();
        scoreText.text = targetScore.ToString();
        coinText.text = targetCoin.ToString();
    }

    private IEnumerator FadeInBackground()
    {
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f,
                                 elapsed / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private IEnumerator SlideInCard()
    {
        float elapsed = 0f;
        Vector2 startPos = new Vector2(
            cardOriginalPosition.x,
            cardOriginalPosition.y + slideStartOffsetY
        );

        while (elapsed < cardSlideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / cardSlideDuration);
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float e = 1f + c3 * Mathf.Pow(t - 1f, 3f)
                          + c1 * Mathf.Pow(t - 1f, 2f);

            cardPanel.anchoredPosition = Vector2.LerpUnclamped(
                startPos, cardOriginalPosition, e
            );
            yield return null;
        }

        cardPanel.anchoredPosition = cardOriginalPosition;
    }

    // ==============================
    // Tombol
    // ==============================

    public void OnRetry()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;
        Time.timeScale = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        string activeSceneName = SceneManager.GetActiveScene().name;
        if (Transition.Instance != null)
            Transition.Instance.TransitionToScene(activeSceneName);
        else
            GameManager.Instance?.LoadScene(activeSceneName);
    }

    public void OnContinue()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;
        Time.timeScale = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (currentConfig == null)
        {
            isTransitioning = false;
            return;
        }

        // CompleteCurrentLevel() TIDAK dipanggil di sini karena sudah
        // dipanggil sebelum Show() (dari TutorialManager/BossCinematic).
        // Memanggil dua kali menyebabkan skor & trash terakumulasi ganda.

        if (!string.IsNullOrEmpty(currentConfig.nextSceneName))
        {
            if (Transition.Instance != null)
                Transition.Instance.TransitionToScene(currentConfig.nextSceneName);
            else
                GameManager.Instance?.LoadScene(currentConfig.nextSceneName);
        }
    }

    private ResultConfig currentConfig;
}
