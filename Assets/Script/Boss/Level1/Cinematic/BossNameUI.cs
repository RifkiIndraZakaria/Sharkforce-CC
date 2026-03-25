using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BossNameUI : MonoBehaviour
{
    public static BossNameUI Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text bossNameText;
    [SerializeField] private TMP_Text bossSubtitleText;
    [SerializeField] private Image topBar;     // garis atas
    [SerializeField] private Image bottomBar;  // garis bawah

    [Header("Animasi")]
    [SerializeField] private float barExpandDuration = 0.4f;
    [SerializeField] private float textFadeDuration = 0.3f;
    [SerializeField] private float holdDuration = 2f;
    //[SerializeField] private float hideBarWidth = 0f;
    [SerializeField] private float showBarWidth = 600f;

    private void Awake()
    {
        Instance = this;
        canvasGroup.alpha = 0f;
    }

    public IEnumerator ShowBossName(string name, string subtitle)
    {
        bossNameText.text = name;
        bossSubtitleText.text = subtitle;
        canvasGroup.alpha = 1f;

        // Set bar ke lebar 0
        SetBarWidth(topBar, 0f);
        SetBarWidth(bottomBar, 0f);
        bossNameText.alpha = 0f;
        bossSubtitleText.alpha = 0f;

        // Expand bar dari tengah ke kiri dan kanan
        float elapsed = 0f;
        while (elapsed < barExpandDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / barExpandDuration);
            float e = 1f - Mathf.Pow(1f - t, 3f);
            SetBarWidth(topBar, Mathf.Lerp(0f, showBarWidth, e));
            SetBarWidth(bottomBar, Mathf.Lerp(0f, showBarWidth, e));
            yield return null;
        }

        // Fade in teks
        elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / textFadeDuration);
            bossNameText.alpha = t;
            bossSubtitleText.alpha = t * 0.7f;
            yield return null;
        }

        // Tahan
        yield return new WaitForSecondsRealtime(holdDuration);

        // Fade out semua
        elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / textFadeDuration);
            bossNameText.alpha = 1f - t;
            bossSubtitleText.alpha = (1f - t) * 0.7f;
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < barExpandDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / barExpandDuration);
            SetBarWidth(topBar, Mathf.Lerp(showBarWidth, 0f, t));
            SetBarWidth(bottomBar, Mathf.Lerp(showBarWidth, 0f, t));
            yield return null;
        }

        canvasGroup.alpha = 0f;
    }

    private void SetBarWidth(Image bar, float width)
    {
        if (bar == null) return;
        RectTransform rt = bar.rectTransform;
        rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
    }
}