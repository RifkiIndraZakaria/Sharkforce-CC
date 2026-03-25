using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class PhaseTransitionUI : MonoBehaviour
{
    public static PhaseTransitionUI Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image flashImage;   // flash putih/merah
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private TMP_Text phaseSubText;

    [Header("Animasi")]
    [SerializeField] private float flashDuration = 0.2f;
    [SerializeField] private float textHoldDuration = 1.5f;

    private void Awake()
    {
        Instance = this;
        canvasGroup.alpha = 0f;
    }

    public IEnumerator ShowPhaseTransition(int phase,
                                            string subText = "")
    {
        phaseText.text = $"PHASE {phase}";
        phaseSubText.text = subText;
        canvasGroup.alpha = 1f;

        // Flash layar
        flashImage.color = phase == 3
            ? new Color(1f, 0.2f, 0.2f, 0.8f)  // merah fase 3
            : new Color(1f, 1f, 1f, 0.6f);       // putih fase 2

        // Fade out flash
        float elapsed = 0f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / flashDuration;
            Color c = flashImage.color;
            c.a = Mathf.Lerp(flashImage.color.a, 0f, t);
            flashImage.color = c;
            yield return null;
        }

        // Teks muncul
        phaseText.alpha = 0f;
        phaseSubText.alpha = 0f;

        elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / 0.3f;
            phaseText.alpha = t;
            phaseSubText.alpha = t * 0.7f;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(textHoldDuration);

        // Fade out teks
        elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / 0.3f;
            phaseText.alpha = 1f - t;
            phaseSubText.alpha = (1f - t) * 0.7f;
            yield return null;
        }

        canvasGroup.alpha = 0f;
    }
}