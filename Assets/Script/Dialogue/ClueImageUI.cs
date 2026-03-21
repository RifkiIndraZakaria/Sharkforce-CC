using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ClueImageUI : MonoBehaviour
{
    public static ClueImageUI Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform clueCard;
    [SerializeField] private Image clueImage;
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private Button closeButton;

    [Header("Animasi")]
    [SerializeField] private float slideDuration = 0.4f;
    [SerializeField] private float fadeInDuration = 0.3f;
    [SerializeField] private float slideStartY = -600f; // posisi awal dari bawah

    [Header("Audio")]
    [SerializeField] private AudioClip defaultClueSFX; // Ganti nama agar lebih jelas sebagai fallback

    private Vector2 cardShowPosition;
    private Vector2 cardHidePosition;
    private bool isShowing = false;
    private System.Action onCloseCallback;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Simpan posisi show
        cardShowPosition = clueCard.anchoredPosition;
        cardHidePosition = new Vector2(
            cardShowPosition.x,
            cardShowPosition.y + slideStartY
        );

        // Sembunyikan di awal
        clueCard.anchoredPosition = cardHidePosition;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        closeButton.onClick.AddListener(Hide);
    }

    // Dipanggil dari DialogueManager
    public void Show(Sprite image, string caption, AudioClip customSFX = null, System.Action onClose = null)
    {
        if (isShowing) return;

        clueImage.sprite = image;
        captionText.text = caption;
        onCloseCallback = onClose;

        // --- UBAH LOGIKA AUDIO MENJADI SEPERTI INI ---
        // Jika ada suara khusus dari dialog, putar suara itu.
        // Jika tidak ada, putar suara default (jika dipasang di Inspector).
        if (customSFX != null)
        {
            SoundManager.Instance?.PlaySFX(customSFX);
        }
        else if (defaultClueSFX != null)
        {
            SoundManager.Instance?.PlaySFX(defaultClueSFX);
        }
        // ---------------------------------------------

        StartCoroutine(ShowSequence());
    }

    public void Hide()
    {
        if (!isShowing) return;
        StartCoroutine(HideSequence());
    }

    private IEnumerator ShowSequence()
    {
        isShowing = true;
        canvasGroup.blocksRaycasts = true;

        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);

            // Ease out back — sedikit overshoot seperti memantul
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f)
                             + c1 * Mathf.Pow(t - 1f, 2f);

            clueCard.anchoredPosition = Vector2.LerpUnclamped(
                cardHidePosition, cardShowPosition, eased
            );

            // Fade in background bersamaan
            canvasGroup.alpha = Mathf.Lerp(0f, 1f,
                                Mathf.Clamp01(elapsed / fadeInDuration));

            yield return null;
        }

        clueCard.anchoredPosition = cardShowPosition;
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
    }

    private IEnumerator HideSequence()
    {
        canvasGroup.interactable = false;

        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);

            // Ease in cubic — cepat turun
            float eased = t * t * t;

            clueCard.anchoredPosition = Vector2.LerpUnclamped(
                cardShowPosition, cardHidePosition, eased
            );

            canvasGroup.alpha = Mathf.Lerp(1f, 0f,
                                Mathf.Clamp01(elapsed / fadeInDuration));

            yield return null;
        }

        clueCard.anchoredPosition = cardHidePosition;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        isShowing = false;

        // Panggil callback setelah tertutup
        onCloseCallback?.Invoke();
        onCloseCallback = null;
    }
}