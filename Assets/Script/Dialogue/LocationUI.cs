using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LocationUI : MonoBehaviour
{
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private CanvasGroup locationBanner;

    public void SetLocation(string name, Sprite background,
                            bool transparent = false)
    {
        StopAllCoroutines();
        locationText.text = name;

        if (backgroundImage != null)
        {
            if (transparent || background == null)
            {
                backgroundImage.color = Color.clear;
                backgroundImage.sprite = null;
            }
            else
            {
                backgroundImage.sprite = background;
                backgroundImage.color = Color.white;
            }
        }

        // Sembunyikan banner juga saat transparan
        if (transparent)
        {
            locationBanner.alpha = 0f;
            return;
        }

        if (!string.IsNullOrEmpty(name))
            StartCoroutine(ShowBanner());
    }

    public void HideInstant()
    {
        StopAllCoroutines();

        if (locationText != null)
            locationText.text = string.Empty;

        if (backgroundImage != null)
        {
            backgroundImage.sprite = null;
            backgroundImage.color = Color.clear;
        }

        if (locationBanner != null)
            locationBanner.alpha = 0f;
    }

    private IEnumerator ShowBanner()
    {
        locationBanner.alpha = 0f;
        float elapsed = 0f;

        while (elapsed < 0.5f)
        {
            elapsed += Time.deltaTime;
            locationBanner.alpha = Mathf.Lerp(0f, 1f,
                                    elapsed / 0.5f);
            yield return null;
        }

        yield return new WaitForSeconds(2f);

        elapsed = 0f;
        while (elapsed < 0.5f)
        {
            elapsed += Time.deltaTime;
            locationBanner.alpha = Mathf.Lerp(1f, 0.7f,
                                    elapsed / 0.5f);
            yield return null;
        }
    }
}
