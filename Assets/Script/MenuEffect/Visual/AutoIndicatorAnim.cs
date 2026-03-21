using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class AutoIndicatorAnim : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private float floatSpeed = 3f;      // Kecepatan naik turun
    [SerializeField] private float floatAmount = 5f;     // Jarak naik turun (pixel)
    [SerializeField] private float blinkSpeed = 4f;      // Kecepatan kedip
    [SerializeField] private float minAlpha = 0.3f;      // Transparansi minimal saat berkedip

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector2 startPos;
    private Coroutine animCoroutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        startPos = rectTransform.anchoredPosition;
    }

    // Fungsi ini yang akan dipanggil untuk menyalakan/mematikan indikator
    public void SetActive(bool isActive)
    {
        gameObject.SetActive(isActive);

        if (isActive)
        {
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(AnimateIndicator());
        }
        else
        {
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            // Reset posisi dan transparansi saat dimatikan
            rectTransform.anchoredPosition = startPos;
            canvasGroup.alpha = 1f;
        }
    }

    private IEnumerator AnimateIndicator()
    {
        float time = 0f;

        while (true)
        {
            time += Time.deltaTime;

            // 1. Efek Naik Turun (Floating) menggunakan gelombang Sinus
            float newY = startPos.y + (Mathf.Sin(time * floatSpeed) * floatAmount);
            rectTransform.anchoredPosition = new Vector2(startPos.x, newY);

            // 2. Efek Kedip (Blinking) memudar antara minAlpha dan 1
            // Mathf.Sin menghasilkan nilai -1 sampai 1. Kita ubah jadi 0 sampai 1.
            float alphaLerp = (Mathf.Sin(time * blinkSpeed) + 1f) / 2f;
            canvasGroup.alpha = Mathf.Lerp(minAlpha, 1f, alphaLerp);

            yield return null; // Tunggu frame berikutnya
        }
    }
}