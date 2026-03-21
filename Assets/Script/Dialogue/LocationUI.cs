using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LocationUI : MonoBehaviour
{
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private CanvasGroup locationBanner;

    public void SetLocation(string name, Sprite background)
    {
        locationText.text = name;
        backgroundImage.sprite = background;
        StartCoroutine(ShowBanner());
    }

    private IEnumerator ShowBanner()
    {
        // Fade in banner lokasi
        locationBanner.alpha = 0f;
        float elapsed = 0f;

        while (elapsed < 0.5f)
        {
            elapsed += Time.deltaTime;
            locationBanner.alpha = Mathf.Lerp(0f, 1f, elapsed / 0.5f);
            yield return null;
        }

        // Tahan 2 detik
        yield return new WaitForSeconds(2f);

        // Fade out banner (tetap tampil tapi lebih transparan)
        elapsed = 0f;
        while (elapsed < 0.5f)
        {
            elapsed += Time.deltaTime;
            locationBanner.alpha = Mathf.Lerp(1f, 0.7f, elapsed / 0.5f);
            yield return null;
        }
    }
}