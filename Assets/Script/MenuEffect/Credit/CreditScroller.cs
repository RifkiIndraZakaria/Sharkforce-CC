using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.InputSystem; // WAJIB DITAMBAHKAN untuk sistem baru

public class CreditScroller : MonoBehaviour
{
    [Header("Referensi UI Text")]
    public RectTransform creditsText;
    public float scrollSpeed = 50f;
    public float endYPosition = 2500f;

    [Header("Scene Tujuan")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Audio (Terhubung ke SoundManager)")]
    public AudioClip creditMusic;
    public float musicFadeDuration = 2f;

    [Header("Visual Slideshow Pendamping")]
    public Image slideshowImage;
    public Sprite[] slideshowSprites;
    public float timePerSlide = 4f;
    public float imageFadeDuration = 1.5f;

    private void Start()
    {
        if (SoundManager.Instance != null && creditMusic != null)
        {
            SoundManager.Instance.PlayMusic(creditMusic, musicFadeDuration);
        }

        if (slideshowImage != null && slideshowSprites.Length > 0)
        {
            Color startColor = slideshowImage.color;
            startColor.a = 0f;
            slideshowImage.color = startColor;

            StartCoroutine(SlideshowRoutine());
        }
    }

    private void Update()
    {
        // 1. Gulirkan teks ke atas secara default
        creditsText.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;

        // Siapkan variabel pendeteksi input
        bool isSpeedingUp = false;
        bool isSkipping = false;

        // 2. CEK INPUT SYSTEM BARU (Keyboard, Mouse, & Touchscreen)

        // Cek Keyboard
        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.isPressed) isSpeedingUp = true;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) isSkipping = true;
        }

        // Cek Mouse
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.isPressed) isSpeedingUp = true;
        }

        // Cek Touchscreen (Sangat berguna jika game ini di-build ke Android/iOS nantinya)
        if (Touchscreen.current != null)
        {
            if (Touchscreen.current.primaryTouch.press.isPressed) isSpeedingUp = true;
        }

        // Cek Gamepad (Opsional: Tekan tombol "Selatan" / A di Xbox / X di PlayStation)
        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonSouth.isPressed) isSpeedingUp = true;
            if (Gamepad.current.buttonEast.wasPressedThisFrame) isSkipping = true; // Tombol B / Bulat untuk Skip
        }

        // 3. Terapkan logika Input
        if (isSpeedingUp)
        {
            // Kecepatan dikali 2 saat tombol ditahan
            creditsText.anchoredPosition += Vector2.up * scrollSpeed * 2 * Time.deltaTime;
        }

        if (creditsText.anchoredPosition.y >= endYPosition || isSkipping)
        {
            ReturnToMenu();
        }
    }

    private IEnumerator SlideshowRoutine()
    {
        int currentIndex = 0;
        while (true)
        {
            slideshowImage.sprite = slideshowSprites[currentIndex];
            yield return StartCoroutine(FadeImageAlpha(0f, 1f, imageFadeDuration));
            yield return new WaitForSeconds(timePerSlide);
            yield return StartCoroutine(FadeImageAlpha(1f, 0f, imageFadeDuration));
            currentIndex = (currentIndex + 1) % slideshowSprites.Length;
        }
    }

    private IEnumerator FadeImageAlpha(float startAlpha, float endAlpha, float duration)
    {
        float elapsed = 0f;
        Color c = slideshowImage.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(startAlpha, endAlpha, elapsed / duration);
            slideshowImage.color = c;
            yield return null;
        }

        c.a = endAlpha;
        slideshowImage.color = c;
    }

    private void ReturnToMenu()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.StopMusic(musicFadeDuration);
        }
        SceneManager.LoadScene(mainMenuSceneName);
    }
}