using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class ClueImageUI : MonoBehaviour
{
    public static ClueImageUI Instance { get; private set; }

    [Header("Sesuai Hierarki Baru")]
    [SerializeField] private CanvasGroup canvasGroup;       // Pasang di CluePanel
    [SerializeField] private RectTransform sunrayRect;      // Pasang object "Sunray"
    [SerializeField] private RectTransform objectBtnRect;   // Pasang object "ObjectBtn"
    [SerializeField] private Button objectButton;           // Pasang komponen Button dari "ObjectBtn"
    [SerializeField] private Image clueImage;               // Pasang object "Image" (anaknya ObjectBtn)
    [SerializeField] private TMP_Text labelText;            // Pasang object "Label"

    [Header("Pengaturan Animasi")]
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField] private float slideStartY = -600f;     // Jarak awal dari bawah layar
    [SerializeField] private float sunrayRotateSpeed = 45f; // Kecepatan putar cahaya

    [Header("Audio")]
    [SerializeField] private AudioClip defaultClueSFX;

    private Vector2 showPosition;
    private Vector2 hidePosition;
    private bool isShowing = false;
    private System.Action onCloseCallback;
    private bool isConfigured = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        ResolveReferences();
        if (!ValidateConfiguration())
        {
            Debug.LogWarning("[ClueImageUI] Referensi UI belum lengkap. Komponen dinonaktifkan agar scene tidak error.", this);
            enabled = false;
            return;
        }

        // Simpan posisi tengah (saat tampil) dan posisi bawah (saat sembunyi)
        showPosition = objectBtnRect.anchoredPosition;
        hidePosition = new Vector2(showPosition.x, showPosition.y + slideStartY);

        // Setup awal saat game mulai
        objectBtnRect.anchoredPosition = hidePosition;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (sunrayRect != null) sunrayRect.gameObject.SetActive(false);

        // Daftarkan fungsi Hide saat object ditap/diklik
        if (objectButton != null) objectButton.onClick.AddListener(Hide);
        isConfigured = true;
    }

    public void Show(Sprite image, string caption, AudioClip customSFX = null, System.Action onClose = null)
    {
        if (!isConfigured)
            return;

        if (isShowing) return;
        isShowing = true;

        clueImage.sprite = image;
        labelText.text = caption;
        onCloseCallback = onClose;

        if (customSFX != null) SoundManager.Instance?.PlaySFX(customSFX);
        else if (defaultClueSFX != null) SoundManager.Instance?.PlaySFX(defaultClueSFX);

        canvasGroup.blocksRaycasts = true;

        // Reset semua animasi yang mungkin sedang jalan
        objectBtnRect.DOKill();
        canvasGroup.DOKill();
        if (sunrayRect != null) sunrayRect.DOKill();

        // 1. SET POSISI DARI BAWAH & UKURAN KECIL
        objectBtnRect.anchoredPosition = hidePosition;
        objectBtnRect.localScale = new Vector3(0.3f, 0.3f, 1f);

        // 2. ANIMASI NAIK & MUNCUL
        canvasGroup.DOFade(1f, slideDuration);
        objectBtnRect.DOAnchorPos(showPosition, slideDuration).SetEase(Ease.OutCubic);

        // 3. EFEK "MEMANTUL KE DEPAN" (Scale Bounce)
        objectBtnRect.DOScale(1f, slideDuration).SetEase(Ease.OutBack);

        // 4. ANIMASI SUNRAY BERPUTAR
        if (sunrayRect != null)
        {
            sunrayRect.gameObject.SetActive(true);
            sunrayRect.localEulerAngles = Vector3.zero;

            // Loop rotasi 360 derajat tiada henti
            sunrayRect.DORotate(new Vector3(0, 0, -360), 360f / sunrayRotateSpeed, RotateMode.FastBeyond360)
                      .SetLoops(-1, LoopType.Restart)
                      .SetEase(Ease.Linear);
        }

        canvasGroup.interactable = true;
    }

    public void Hide()
    {
        if (!isConfigured)
            return;

        if (!isShowing) return;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        objectBtnRect.DOKill();
        canvasGroup.DOKill();
        if (sunrayRect != null) sunrayRect.DOKill();

        // 1. EFEK DITEKAN (Membesar sedikit sejenak, lalu mengecil tajam)
        objectBtnRect.DOScale(1.1f, 0.1f).OnComplete(() => {

            objectBtnRect.DOScale(0.5f, 0.35f).SetEase(Ease.InBack);

            // Matikan sunray saat mulai mengecil
            if (sunrayRect != null) sunrayRect.gameObject.SetActive(false);
        });

        // 2. FADE OUT (Memudar keseluruhan)
        canvasGroup.DOFade(0f, 0.45f).OnComplete(() => {
            isShowing = false;
            onCloseCallback?.Invoke();
            onCloseCallback = null;
        });
    }

    private void ResolveReferences()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (objectButton == null)
            objectButton = GetComponentInChildren<Button>(true);

        if (objectBtnRect == null)
            objectBtnRect = objectButton != null
                ? objectButton.GetComponent<RectTransform>()
                : GetComponentInChildren<RectTransform>(true);

        if (clueImage == null && objectButton != null)
            clueImage = objectButton.GetComponentInChildren<Image>(true);

        if (labelText == null)
            labelText = GetComponentInChildren<TMP_Text>(true);

        if (sunrayRect == null)
        {
            Transform sunray = transform.Find("Sunray");
            if (sunray == null)
                sunray = FindDeepChild(transform, "Sunray");

            if (sunray != null)
                sunrayRect = sunray as RectTransform;
        }
    }

    private bool ValidateConfiguration()
    {
        return canvasGroup != null &&
               objectBtnRect != null &&
               objectButton != null &&
               clueImage != null &&
               labelText != null;
    }

    private Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            Transform found = FindDeepChild(child, childName);
            if (found != null)
                return found;
        }

        return null;
    }
}
