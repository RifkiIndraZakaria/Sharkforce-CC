using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class GameOverUI : MonoBehaviour
{
    public bool IsShowing { get; private set; }

    [Header("Panel")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform cardPanel;

    [Header("Teks")]
    [SerializeField] private TMP_Text deathCauseText;
    [SerializeField] private TMP_Text lifeTimeText;
    [SerializeField] private TMP_Text trashText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text coinText;

    [Header("Tombol")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Animasi")]
    [SerializeField] private float fadeInDuration = 0.8f;
    [SerializeField] private float cardSlideDuration = 0.6f;
    [SerializeField] private float countUpDuration = 1.5f;
    [SerializeField] private float delayBeforeShow = 1.5f;
    [SerializeField] private float slideStartOffsetY = -300f; // jarak awal dari bawah
    [SerializeField] private Vector2 cardOriginalPosition; // simpan posisi asli card

    [Header("Scene")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private bool isTransitioning;

    private void Awake()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        // Simpan posisi asli card sebelum digeser
        cardOriginalPosition = cardPanel.anchoredPosition;

        // Sembunyikan card di bawah layar
        cardPanel.anchoredPosition = new Vector2(
            cardOriginalPosition.x,
            cardOriginalPosition.y + slideStartOffsetY
        );
    }



    public void ShowGameOver()
    {
        // Jangan tampilkan Game Over kalau Result sudah muncul
        if (ResultUI.Instance != null && ResultUI.Instance.IsShowing)
        {
            Debug.Log("Result sudah tampil, Game Over dibatalkan");
            return;
        }

        StartCoroutine(GameOverSequence());
    }

    private IEnumerator GameOverSequence()
    {
        IsShowing = true;
        yield return new WaitForSeconds(delayBeforeShow);

        PopulateData();

        // 1. PERBAIKAN: Jalankan Fade dan Slide secara BERSAMAAN
        StartCoroutine(FadeInBackground());
        yield return StartCoroutine(SlideInCard()); // Tunggu sampai slide selesai

        // 2. Count up angka dimulai setelah kartu selesai muncul
        yield return StartCoroutine(CountUpStats());

        // 3. Aktifkan interaksi tombol
        retryButton.interactable = true;
        mainMenuButton.interactable = true;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    private void PopulateData()
    {
        var data = GameManager.Instance?.Data;
        if (data == null) return;

        deathCauseText.text = $"{data.deathCause}";
        lifeTimeText.text = $"00:00";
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
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / countUpDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            float currentTime = Mathf.Lerp(0f, targetTime, eased);
            int minutes = Mathf.FloorToInt(currentTime / 60f);
            int seconds = Mathf.FloorToInt(currentTime % 60f);
            lifeTimeText.text = $"{minutes:00}:{seconds:00}";

            trashText.text = Mathf.FloorToInt(Mathf.Lerp(0, targetTrash, eased)).ToString();
            objectiveText.text = Mathf.FloorToInt(Mathf.Lerp(0, targetObjective, eased)).ToString();
            scoreText.text = Mathf.FloorToInt(Mathf.Lerp(0, targetScore, eased)).ToString();
            coinText.text = Mathf.FloorToInt(Mathf.Lerp(0, targetCoin, eased)).ToString();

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
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeInDuration);
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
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
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / cardSlideDuration);

            // PERBAIKAN: Efek Overshoot (Ease Out Back) agar kartu seolah memantul elegan
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            // Menggunakan LerpUnclamped karena nilai eased bisa sedikit lebih dari 1 saat memantul
            cardPanel.anchoredPosition = Vector2.LerpUnclamped(
                startPos,
                cardOriginalPosition,
                eased
            );

            yield return null;
        }

        cardPanel.anchoredPosition = cardOriginalPosition;
    }

    public void OnRetry()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;
        IsShowing = false;
        Time.timeScale = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        string activeSceneName = SceneManager.GetActiveScene().name;
        if (Transition.Instance != null)
            Transition.Instance.TransitionToScene(activeSceneName);
        else
            SceneManager.LoadScene(activeSceneName);
    }

    public void OnMainMenu()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;
        IsShowing = false;
        Time.timeScale = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (Transition.Instance != null)
            Transition.Instance.TransitionToScene(mainMenuScene);
        else
            SceneManager.LoadScene(mainMenuScene);
    }
}
