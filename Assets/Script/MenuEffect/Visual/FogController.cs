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
        // Panggil dengan Instance karena Start hanya jalan saat Play Mode
        if (MapManager.Instance != null)
        {
            RefreshFog(false, MapManager.Instance.Progress);
        }
    }

    // Tambahkan parameter MapProgressData di sini
    public void RefreshFog(bool animated, MapProgressData progress)
    {
        // Cegah error jika progress kosong
        if (progress == null) return; 

        bool shouldShowFog = !progress.IsCompleted(triggerLevel);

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