using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class FogController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image fogImage;
    [SerializeField] private CanvasGroup fogCanvasGroup;

    [Header("Setting")]
    [SerializeField] private LevelData triggerLevel;  // level yang harus selesai
    [SerializeField] private float fadeDuration = 2f;

    private void Start()
    {
        // Cek apakah kabut perlu ditampilkan
        RefreshFog(false);
    }

    public void RefreshFog(bool animated)
    {
        bool shouldShowFog = !MapManager.Instance.Progress
                             .IsCompleted(triggerLevel);

        if (shouldShowFog)
        {
            fogCanvasGroup.alpha = 1f;
        }
        else
        {
            if (animated)
                StartCoroutine(FadeOutFog());
            else
                fogCanvasGroup.alpha = 0f;
        }
    }

    private IEnumerator FadeOutFog()
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            fogCanvasGroup.alpha = Mathf.Lerp(1f, 0f,
                                    elapsed / fadeDuration);
            yield return null;
        }
        fogCanvasGroup.alpha = 0f;
    }
}