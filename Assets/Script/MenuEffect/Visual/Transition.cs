using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class Transition : MonoBehaviour
{
    public static Transition Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text transitionText;
    [SerializeField] private TMP_Text subText;

    [Header("Durasi")]
    [SerializeField] private float fadeOutDuration = 0.5f; // gelap
    [SerializeField] private float holdDuration = 1f;   // tahan gelap
    [SerializeField] private float fadeInDuration = 0.5f; // terang kembali
    [SerializeField] private float textFadeDuration = 0.3f;

    private Canvas rootCanvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        //DontDestroyOnLoad(gameObject);
        //rootCanvas = GetComponent<Canvas>();

        //if (rootCanvas != null)
        //    rootCanvas.sortingOrder = 9999;

        // UBAH ALPHA MENJADI 1f (Bukan 0f)
        // Agar saat scene baru dimuat, layarnya langsung start dalam kondisi hitam penuh.
        // Nanti otomatis dibuat transparan kembali oleh metode FadeIn() dari DialogueManager.
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (transitionText != null) transitionText.alpha = 0f;
        if (subText != null) subText.alpha = 0f;
    }

    private void Start()
    {
        // Otomatis lakukan Fade In setiap kali scene baru dimulai
        FadeIn();
    }

    // ==============================
    // Public methods
    // ==============================

    // Transisi ke scene Unity
    public void TransitionToScene(string sceneName,
                                  string locationText = "",
                                  string subLocationText = "")
    {
        PrepareForTransition();
        StartCoroutine(TransitionSequence(sceneName, null,
                        locationText, subLocationText));
    }

    // Transisi ke DialogueScene lain (tanpa pindah scene Unity)
    public void TransitionToDialogue(DialogueScene dialogueScene,
                                     string locationText = "",
                                     string subLocationText = "")
    {
        PrepareForTransition();
        StartCoroutine(TransitionSequence("", dialogueScene,
                        locationText, subLocationText));
    }

    // Hanya fade in (saat scene baru dimuat)
    public void FadeIn()
    {
        PrepareForTransition();
        StartCoroutine(FadeInOnly());
    }

    // ==============================
    // Coroutines
    // ==============================

    private IEnumerator TransitionSequence(string sceneName,
                                           DialogueScene dialogueScene,
                                           string locationText,
                                           string subLocationText)
    {
        // 1. Blokir input
        canvasGroup.blocksRaycasts = true;

        // 2. Fade to black
        yield return StartCoroutine(FadeToBlack());

        // 3. Tampilkan teks lokasi
        if (!string.IsNullOrEmpty(locationText))
            yield return StartCoroutine(ShowText(locationText, subLocationText));

        // 4. Tahan sebentar
        yield return new WaitForSecondsRealtime(holdDuration);

        // 5. Sembunyikan teks
        yield return StartCoroutine(HideText());

        // 6. Muat scene atau dialogue baru
        if (!string.IsNullOrEmpty(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            yield return null; // tunggu satu frame
        }
        else if (dialogueScene != null)
        {
            DialogueManager.Instance?.StartDialogue(dialogueScene);
        }

        // 7. Fade from black
        yield return StartCoroutine(FadeFromBlack());

        canvasGroup.blocksRaycasts = false;
    }

    public void SnapToBlack()
    {
        PrepareForTransition();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }
    }

    private IEnumerator FadeToBlack()
    {
        float startAlpha = canvasGroup.alpha; // Ambil nilai alpha saat ini
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            // Gunakan startAlpha, jangan hardcode 0f, agar tidak kembali transparan
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, elapsed / fadeOutDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private IEnumerator FadeFromBlack()
    {
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f,
                                 elapsed / fadeInDuration);
            yield return null;
        }
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
    }

    private IEnumerator ShowText(string main, string sub)
    {
        transitionText.text = main;
        subText.text = sub;

        float elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / textFadeDuration);

            transitionText.alpha = Mathf.Lerp(0f, 1f, t);
            if (!string.IsNullOrEmpty(sub))
                subText.alpha = Mathf.Lerp(0f, 0.7f, t);

            yield return null;
        }
    }

    private IEnumerator HideText()
    {
        float elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / textFadeDuration);

            transitionText.alpha = Mathf.Lerp(1f, 0f, t);
            subText.alpha = Mathf.Lerp(0.7f, 0f, t);

            yield return null;
        }
    }

    private IEnumerator FadeInOnly()
    {
        canvasGroup.alpha = 1f;
        yield return StartCoroutine(FadeFromBlack());
    }

    public IEnumerator FadeToBlackOnly()
    {
        PrepareForTransition();
        canvasGroup.blocksRaycasts = true;
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, elapsed / fadeOutDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private void PrepareForTransition()
    {
        gameObject.SetActive(true);
        StopAllCoroutines();

        //if (rootCanvas != null)
        //    rootCanvas.sortingOrder = 9999;

        //transform.SetAsLastSibling();

        if (transitionText != null)
            transitionText.alpha = 0f;

        if (subText != null)
            subText.alpha = 0f;
    }
}
