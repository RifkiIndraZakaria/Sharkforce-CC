using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LevelInfoPanel : MonoBehaviour
{
    public static LevelInfoPanel Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform panel;

    [Header("Konten")]
    [SerializeField] private Image previewImage;
    [SerializeField] private TMP_Text levelNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private TMP_Text levelTypeText;  // "BOSS" / "FINAL BOSS" / kosong

    [Header("Score Rating")]
    [SerializeField] private Image bronzeStar;
    [SerializeField] private Image silverStar;
    [SerializeField] private Image goldStar;
    [SerializeField] private Color starActiveColor = Color.yellow;
    [SerializeField] private Color starInactiveColor = Color.gray;

    [Header("Tombol")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button closeButton;

    [Header("Animasi")]
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float slideOffset = 80f;

    private LevelData currentLevel;
    private Vector2 panelOriginalPos;
    private Coroutine animCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        panelOriginalPos = panel.anchoredPosition;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        closeButton.onClick.AddListener(Hide);
        playButton.onClick.AddListener(OnPlay);
    }

    // Dipanggil dari LevelNode saat diklik
    public void Show(LevelData level, MapProgressData progress)
    {
        currentLevel = level;
        PopulateData(level, progress);

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(ShowAnimation());
    }

    public void Hide()
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(HideAnimation());
    }

    // ==============================
    // Isi data panel
    // ==============================

    private void PopulateData(LevelData level, MapProgressData progress)
    {
        // Preview image
        previewImage.sprite = level.levelPreview;
        previewImage.gameObject.SetActive(level.levelPreview != null);

        // Nama dan deskripsi
        levelNameText.text = level.levelName;
        descriptionText.text = level.description;

        // Tipe level
        switch (level.levelType)
        {
            case LevelType.Boss:
                levelTypeText.text = "BOSS";
                levelTypeText.color = Color.red;
                levelTypeText.gameObject.SetActive(true);
                break;
            case LevelType.FinalBoss:
                levelTypeText.text = "FINAL BOSS";
                levelTypeText.color = new Color(1f, 0.5f, 0f);
                levelTypeText.gameObject.SetActive(true);
                break;
            default:
                levelTypeText.gameObject.SetActive(false);
                break;
        }

        // Skor terbaik
        int bestScore = progress.GetBestScore(level);
        bestScoreText.text = bestScore > 0
                               ? $"Best: {bestScore:N0}"
                               : "Belum dimainkan";

        // Rating bintang
        UpdateStars(level, bestScore);
    }

    private void UpdateStars(LevelData level, int bestScore)
    {
        bool hasBronze = bestScore >= level.bronzeScore;
        bool hasSilver = bestScore >= level.silverScore;
        bool hasGold = bestScore >= level.goldScore;

        bronzeStar.color = hasBronze ? starActiveColor : starInactiveColor;
        silverStar.color = hasSilver ? starActiveColor : starInactiveColor;
        goldStar.color = hasGold ? starActiveColor : starInactiveColor;
    }

    private void OnPlay()
    {
        if (currentLevel == null)
        {
            Debug.LogError("currentLevel null di OnPlay!");
            return;
        }

        Debug.Log($"OnPlay level type: {currentLevel.GetType().FullName}");

        Hide();
        MapManager.Instance?.LoadLevel(currentLevel);
    }

    // ==============================
    // Animasi
    // ==============================

    private IEnumerator ShowAnimation()
    {
        canvasGroup.blocksRaycasts = true;

        Vector2 startPos = new Vector2(
            panelOriginalPos.x,
            panelOriginalPos.y - slideOffset
        );
        panel.anchoredPosition = startPos;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float e = 1f - Mathf.Pow(1f - t, 3f);

            panel.anchoredPosition = Vector2.LerpUnclamped(
                startPos, panelOriginalPos, e
            );
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }

        panel.anchoredPosition = panelOriginalPos;
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
    }

    private IEnumerator HideAnimation()
    {
        canvasGroup.interactable = false;

        Vector2 targetPos = new Vector2(
            panelOriginalPos.x,
            panelOriginalPos.y - slideOffset
        );

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float e = t * t;

            panel.anchoredPosition = Vector2.LerpUnclamped(
                panelOriginalPos, targetPos, e
            );
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        panel.anchoredPosition = panelOriginalPos;
    }
}