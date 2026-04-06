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
    [SerializeField] private CanvasGroup darkOverlayGroup; // Tarik DarkOverlay yang dibuat di Tahap 1 ke sini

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
    [SerializeField] private Button btnPrevLevel;
    [SerializeField] private Button btnNextLevel;

    [Header("Navigation Buttons")]
    [SerializeField] private CanvasGroup navButtonsGroup;

    [Header("Animasi")]
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float slideOffset = 80f;

    private LevelNode currentNode;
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

        btnPrevLevel?.onClick.AddListener(() => SwitchNode(false));
        btnNextLevel?.onClick.AddListener(() => SwitchNode(true));
    }

    // Dipanggil dari LevelNode saat diklik
    public void Show(LevelNode node, MapProgressData progress)
    {
        currentNode = node; // Simpan node, bukan cuma datanya
        PopulateData(node.Data, progress);

        // Zoom kamera
        MapScrollController.Instance?.FocusOnNode(node.RectTransform);

        // Update nyala/mati tombol panah
        RefreshNavButtons();

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(ShowAnimation());
    }

    public void Hide()
    {
        // Kembalikan Map ke ukuran semula
        MapScrollController.Instance?.ResetFocus();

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
        if (currentNode == null || currentNode.Data == null)
        {
            Debug.LogError("currentNode null di OnPlay!");
            return;
        }

        Hide();
        MapManager.Instance?.LoadLevel(currentNode.Data);
    }

    // ==============================
    // Animasi
    // ==============================

    private IEnumerator ShowAnimation()
    {
        canvasGroup.blocksRaycasts = true;

        // Pastikan tombol bisa diklik saat muncul
        if (navButtonsGroup != null)
        {
            navButtonsGroup.interactable = true;
            navButtonsGroup.blocksRaycasts = true;
        }

        Vector2 startPos = new Vector2(
            panelOriginalPos.x + slideOffset,
            panelOriginalPos.y
        );
        panel.anchoredPosition = startPos;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float e = 1f - Mathf.Pow(1f - t, 3f);

            panel.anchoredPosition = Vector2.LerpUnclamped(startPos, panelOriginalPos, e);
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

            // --- TAMBAHAN: Panah ikut memudar muncul (Fade In) ---
            if (navButtonsGroup != null) navButtonsGroup.alpha = Mathf.Lerp(0f, 1f, t);

            // Efek redup background (dari langkah sebelumnya)
            if (darkOverlayGroup != null) darkOverlayGroup.alpha = Mathf.Lerp(0f, 0.7f, t);

            yield return null;
        }

        panel.anchoredPosition = panelOriginalPos;
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
    }

    private IEnumerator HideAnimation()
    {
        canvasGroup.interactable = false;

        // Matikan interaksi tombol saat mulai menghilang
        if (navButtonsGroup != null)
        {
            navButtonsGroup.interactable = false;
            navButtonsGroup.blocksRaycasts = false;
        }

        Vector2 targetPos = new Vector2(
            panelOriginalPos.x + slideOffset,
            panelOriginalPos.y
        );

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float e = t * t;

            panel.anchoredPosition = Vector2.LerpUnclamped(panelOriginalPos, targetPos, e);
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

            // --- TAMBAHAN: Panah ikut memudar hilang (Fade Out) ---
            if (navButtonsGroup != null) navButtonsGroup.alpha = Mathf.Lerp(1f, 0f, t);

            if (darkOverlayGroup != null) darkOverlayGroup.alpha = Mathf.Lerp(darkOverlayGroup.alpha, 0f, t);

            yield return null;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        panel.anchoredPosition = panelOriginalPos;
    }

    private void SwitchNode(bool isNext)
    {
        if (currentNode == null) return;

        LevelNode targetNode = MapManager.Instance?.GetAdjacentUnlockedNode(currentNode, isNext);
        if (targetNode != null)
        {
            currentNode = targetNode;

            // Ganti teks & gambar info panel
            PopulateData(targetNode.Data, MapManager.Instance.Progress);

            // Geser kamera (Pan) ke node yang baru
            MapScrollController.Instance?.FocusOnNode(targetNode.RectTransform);

            // Cek lagi apakah tombol perlu dimatikan (jika sudah mentok)
            RefreshNavButtons();
        }
    }

    private void RefreshNavButtons()
    {
        if (MapManager.Instance == null || currentNode == null) return;

        if (btnPrevLevel != null)
            btnPrevLevel.interactable = MapManager.Instance.GetAdjacentUnlockedNode(currentNode, false) != null;

        if (btnNextLevel != null)
            btnNextLevel.interactable = MapManager.Instance.GetAdjacentUnlockedNode(currentNode, true) != null;
    }
}
