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

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        //DontDestroyOnLoad(gameObject);

        // Transparan di awal
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (transitionText != null) transitionText.alpha = 0f;
        if (subText != null) subText.alpha = 0f;
    }

    // ==============================
    // Public methods
    // ==============================

    // Transisi ke scene Unity
    public void TransitionToScene(string sceneName,
                                  string locationText = "",
                                  string subLocationText = "")
    {
        StartCoroutine(TransitionSequence(sceneName, null,
                        locationText, subLocationText));
    }

    // Transisi ke DialogueScene lain (tanpa pindah scene Unity)
    public void TransitionToDialogue(DialogueScene dialogueScene,
                                     string locationText = "",
                                     string subLocationText = "")
    {
        StartCoroutine(TransitionSequence("", dialogueScene,
                        locationText, subLocationText));
    }

    // Hanya fade in (saat scene baru dimuat)
    public void FadeIn()
    {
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
        bool hasDisplayText = HasDisplayText(locationText, subLocationText);

        ResetTextVisual();

        // 1. Blokir input
        canvasGroup.blocksRaycasts = true;

        // 2. Fade to black
        yield return StartCoroutine(FadeToBlack());

        // 3. Tampilkan teks lokasi
        if (hasDisplayText)
            yield return StartCoroutine(ShowText(locationText, subLocationText));

        // 4. Tahan sebentar
        yield return new WaitForSecondsRealtime(holdDuration);

        // 5. Sembunyikan teks
        if (hasDisplayText)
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

    private IEnumerator FadeToBlack()
    {
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f,
                                 elapsed / fadeOutDuration);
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

    public void SnapToBlack()
    {
        if (canvasGroup == null)
            return;

        StopAllCoroutines();
        ResetTextVisual();
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
    }

    private IEnumerator ShowText(string main, string sub)
    {
        if (transitionText != null)
            transitionText.text = main;

        if (subText != null)
            subText.text = sub;

        float elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / textFadeDuration);

            if (transitionText != null)
                transitionText.alpha = string.IsNullOrWhiteSpace(main)
                    ? 0f
                    : Mathf.Lerp(0f, 1f, t);

            if (subText != null && !string.IsNullOrWhiteSpace(sub))
                subText.alpha = Mathf.Lerp(0f, 0.7f, t);

            yield return null;
        }

        if (transitionText != null)
            transitionText.alpha = string.IsNullOrWhiteSpace(main) ? 0f : 1f;

        if (subText != null)
            subText.alpha = string.IsNullOrWhiteSpace(sub) ? 0f : 0.7f;
    }

    private IEnumerator HideText()
    {
        float elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / textFadeDuration);

            if (transitionText != null)
                transitionText.alpha = Mathf.Lerp(transitionText.alpha, 0f, t);

            if (subText != null)
                subText.alpha = Mathf.Lerp(subText.alpha, 0f, t);

            yield return null;
        }

        ResetTextVisual();
    }

    private IEnumerator FadeInOnly()
    {
        canvasGroup.alpha = 1f;
        yield return StartCoroutine(FadeFromBlack());
    }

    public IEnumerator FadeToBlackOnly()
    {
        canvasGroup.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f,
                                 elapsed / fadeOutDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private bool HasDisplayText(string main, string sub)
    {
        return !string.IsNullOrWhiteSpace(main) || !string.IsNullOrWhiteSpace(sub);
    }

    private void ResetTextVisual()
    {
        if (transitionText != null)
        {
            transitionText.text = string.Empty;
            transitionText.alpha = 0f;
        }

        if (subText != null)
        {
            subText.text = string.Empty;
            subText.alpha = 0f;
        }
    }
}
