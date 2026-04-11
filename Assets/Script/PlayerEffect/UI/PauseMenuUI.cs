using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class PauseMenuUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform pausePanel;

    [Header("Option")]
    [SerializeField] private OptionUI optionUI; // Ganti referensi GameObject menjadi script OptionUI langsung

    [Header("Tombol")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button optionButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;

    [Header("Animasi")]
    [SerializeField] private float slideDuration = 0.4f;
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float moveToRight = 50;

    [Header("Scene")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private bool isPaused = false;
    private bool isAnimating = false;
    private Vector2 panelShowPosition; // posisi saat tampil
    private Vector2 panelHidePosition; // posisi saat tersembunyi (di luar kiri layar)
    private PlayerHealth playerHealth;
    private PlayerDashCollision playerDashCollision;
    private bool isTransitioning;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        // Hitung posisi show dan hide berdasarkan lebar panel
        float panelWidth = pausePanel.rect.width;
        panelShowPosition = pausePanel.anchoredPosition;
        panelHidePosition = new Vector2(
            panelShowPosition.x + panelWidth + moveToRight, // geser ke kiri layar
            panelShowPosition.y
        );

        // Sembunyikan di awal
        pausePanel.anchoredPosition = panelHidePosition;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void Start()
    {
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        playerDashCollision = FindAnyObjectByType<PlayerDashCollision>();
    }

    private void Update()
    {
        if (playerHealth != null && playerHealth.IsDead) return;

        // --- UBAH BAGIAN INI ---
        // Cek apakah tutorial sedang menge-freeze game (menampilkan teks/dialog)
        // Kita hanya memblokir pause jika game sedang di-freeze oleh tutorial, BUKAN oleh PauseMenu.
        bool isTutorialBlocking = TutorialManager.Instance != null &&
                                  TutorialManager.Instance.IsTutorialActive &&
                                  Time.timeScale == 0f &&
                                  !isPaused;

        if (isTutorialBlocking) return;
        // -----------------------

        if (playerDashCollision != null && playerDashCollision.IsStunned) return;

        bool pressedEscape = Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pressedP = Keyboard.current.pKey.wasPressedThisFrame;

        if ((pressedEscape || pressedP) && !isAnimating)
        {
            if (isPaused)
                Resume();
            else
                Pause();
        }
    }

    private void Pause()
    {
        isPaused = true;

        // UBAH BARIS INI:
        SoundManager.Instance?.PauseGameSFX();

        Time.timeScale = 0f; // freeze game
        StartCoroutine(ShowPanel());
    }

    public void Resume()
    {
        StartCoroutine(HidePanel(() =>
        {
            isPaused = false;

            // Langsung kembalikan waktu ke normal tanpa perlu mengecek tutorial.
            // Karena jika kita bisa pause, berarti kita berhak meng-unpause.
            Time.timeScale = 1f;

            // UBAH BARIS INI:
            SoundManager.Instance?.ResumeGameSFX();
        }));
    }

    private IEnumerator ShowPanel()
    {
        isAnimating = true;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = true;

        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            // Gunakan unscaledDeltaTime karena Time.timeScale = 0
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);

            // Ease out cubic
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            pausePanel.anchoredPosition = Vector2.LerpUnclamped(
                panelHidePosition,
                panelShowPosition,
                eased
            );

            // Fade in background bersamaan
            canvasGroup.alpha = Mathf.Lerp(0f, 1f,
                                Mathf.Clamp01(elapsed / fadeInDuration));

            yield return null;
        }

        pausePanel.anchoredPosition = panelShowPosition;
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        isAnimating = false;
    }

    private IEnumerator HidePanel(System.Action onComplete = null)
    {
        isAnimating = true;
        canvasGroup.interactable = false;

        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);

            // Ease in cubic — lambat di awal, cepat di akhir
            float eased = t * t * t;

            pausePanel.anchoredPosition = Vector2.LerpUnclamped(
                panelShowPosition,
                panelHidePosition,
                eased
            );

            canvasGroup.alpha = Mathf.Lerp(1f, 0f,
                                Mathf.Clamp01(elapsed / fadeInDuration));

            yield return null;
        }

        pausePanel.anchoredPosition = panelHidePosition;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        isAnimating = false;

        onComplete?.Invoke();
    }

    public void OnResume()
    {
        if (!isAnimating) Resume();
    }

    public void OnOption()
    {
        if (isTransitioning)
            return;

        // Panggil fungsi toggle, tidak perlu lagi mematikan mainPanel
        if (optionUI != null)
        {
            optionUI.ToggleOption();
        }
    }

    public void OnMainMenu()
    {
        if (isTransitioning)
            return;

        isTransitioning = true;

        // HAPUS Time.timeScale = 1f; dari sini

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        StartCoroutine(HidePanel(() =>
        {
            // PINDAHKAN KE SINI: 
            // Waktu baru dikembalikan normal tepat sebelum pindah scene, 
            // sehingga tidak ada gameplay yang berjalan selama animasi menu.
            Time.timeScale = 1f;

            if (Transition.Instance != null)
                Transition.Instance.TransitionToScene(mainMenuScene);
            else
                GameManager.Instance?.LoadScene(mainMenuScene);
        }));
    }

    public void OnQuit()
    {
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
                Application.Quit();
    #endif
    }

    // Pastikan timeScale kembali normal kalau scene di-reload
    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
