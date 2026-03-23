using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BossHealthBarUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text bossNameText;
    [SerializeField] private Image phase2Marker; // garis pembatas fase
    [SerializeField] private Image phase3Marker;

    private float targetFill = 1f;
    private float currentFill = 1f;

    private void Awake()
    {
        canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        currentFill = Mathf.Lerp(currentFill, targetFill,
                               Time.deltaTime * 5f);
        fillImage.fillAmount = currentFill;
    }

    public void ShowHealthBar()
    {
        StartCoroutine(FadeIn());
    }

    public void UpdateHealth(float percent)
    {
        targetFill = percent;
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        while (elapsed < 0.5f)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / 0.5f);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }
}