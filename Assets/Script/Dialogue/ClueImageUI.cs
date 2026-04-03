using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using DG.Tweening; // Tambahkan ini di paling atas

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

    public void Show(Sprite image, string caption, AudioClip customSFX = null, System.Action onClose = null)
    {
        if (isShowing) return;
        isShowing = true;

        clueImage.sprite = image;
        captionText.text = caption;
        onCloseCallback = onClose;

        if (customSFX != null) SoundManager.Instance?.PlaySFX(customSFX);
        else if (defaultClueSFX != null) SoundManager.Instance?.PlaySFX(defaultClueSFX);

        canvasGroup.blocksRaycasts = true;
        clueCard.DOKill();
        canvasGroup.DOKill();

        // Pastikan mulai dari bawah
        clueCard.anchoredPosition = cardHidePosition;

        // DOTween: Durasi disamakan persis menjadi 0.4 detik agar harmoni
        float duration = 0.4f;
        canvasGroup.DOFade(1f, duration);
        clueCard.DOAnchorPos(cardShowPosition, duration).SetEase(Ease.OutBack);

        canvasGroup.interactable = true;
    }

    public void Hide()
    {
        if (!isShowing) return;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        clueCard.DOKill();
        canvasGroup.DOKill();

        float duration = 0.4f;

        // DOTween: Slide turun sambil background memudar bersamaan
        canvasGroup.DOFade(0f, duration);
        clueCard.DOAnchorPos(cardHidePosition, duration).SetEase(Ease.InBack)
                .OnComplete(() => {
                    isShowing = false;
                    onCloseCallback?.Invoke();
                    onCloseCallback = null;
                });
    }

}