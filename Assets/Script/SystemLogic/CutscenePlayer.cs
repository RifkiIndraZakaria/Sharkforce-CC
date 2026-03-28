using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;

public class CutscenePlayer : MonoBehaviour
{
    public static CutscenePlayer Instance { get; private set; }

    // ──────────────────────────────────────────
    // Inspector
    // ──────────────────────────────────────────

    [Header("References")]
    [Tooltip("RawImage tempat video dirender.")]
    [SerializeField] private RawImage videoDisplay;

    [Tooltip("Image hitam fullscreen untuk fade in/out.")]
    [SerializeField] private CanvasGroup blackOverlay;

    [Tooltip("(Opsional) Objek hint 'Tekan Space untuk skip'.")]
    [SerializeField] private GameObject skipHint;

    [Header("Fade")]
    [SerializeField] private float fadeInDuration = 0.5f;
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Skip")]
    [Tooltip("Izinkan player menekan Space/klik untuk skip cutscene.")]
    [SerializeField] private bool allowSkip = true;

    [Tooltip("Jeda minimal sebelum skip bisa dilakukan (detik).")]
    [SerializeField] private float skipLockDuration = 1f;

    [Header("Audio")]
    [Tooltip("Kecilkan musik game saat cutscene bermain.")]
    [SerializeField] private bool muteGameMusicDuringCutscene = true;
    [SerializeField] private float musicFadeDuration = 0.5f;

    // ──────────────────────────────────────────
    // Private
    // ──────────────────────────────────────────

    private VideoPlayer videoPlayer;
    private RenderTexture renderTexture;
    private bool isPlaying = false;
    private bool skipPressed = false;

    // ──────────────────────────────────────────
    // Unity Lifecycle
    // ──────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        videoPlayer = GetComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;

        // Sembunyikan di awal
        SetVisible(false);
    }

    private void Update()
    {
        // Deteksi input skip
        if (isPlaying && allowSkip)
        {
            if (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
                UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
            {
                skipPressed = true;
            }
        }
    }

    // ──────────────────────────────────────────
    // Public API
    // ──────────────────────────────────────────

    /// <summary>
    /// Putar cutscene. Yield coroutine ini untuk menunggu sampai selesai.
    /// </summary>
    public IEnumerator PlayCutscene(VideoClip clip)
    {
        if (clip == null) yield break;
        if (isPlaying) yield break;

        isPlaying = true;
        skipPressed = false;

        // ── 1. Persiapan RenderTexture sesuai resolusi video ──
        PrepareRenderTexture(clip);

        // ── 2. Tampilkan overlay, pause game ──
        SetVisible(true);
        blackOverlay.alpha = 1f;
        Time.timeScale = 0f;

        // ── 3. Kecilkan musik game (opsional) ──
        if (muteGameMusicDuringCutscene)
            SoundManager.Instance?.StopMusic(musicFadeDuration);

        // ── 4. Load dan siapkan video ──
        videoPlayer.clip = clip;
        videoPlayer.Prepare();
        yield return new WaitUntil(() => videoPlayer.isPrepared);

        // ── 5. Fade in dari hitam ──
        videoPlayer.Play();
        yield return StartCoroutine(Fade(1f, 0f, fadeInDuration));

        // Tampilkan hint skip
        if (skipHint != null && allowSkip)
            skipHint.SetActive(true);

        // Aktifkan skip setelah lockDuration
        float lockTimer = 0f;
        bool skipEnabled = false;

        // ── 6. Tunggu video selesai atau di-skip ──
        while (videoPlayer.isPlaying)
        {
            // Hitung waktu realtime agar tidak terpengaruh timeScale
            lockTimer += Time.unscaledDeltaTime;
            if (lockTimer >= skipLockDuration) skipEnabled = true;

            if (skipEnabled && skipPressed) break;

            yield return null;
        }

        // ── 7. Fade out ke hitam ──
        if (skipHint != null) skipHint.SetActive(false);
        yield return StartCoroutine(Fade(0f, 1f, fadeOutDuration));

        // ── 8. Stop dan bersihkan ──
        videoPlayer.Stop();
        videoPlayer.clip = null;

        // ── 9. Kembalikan game ──
        SetVisible(false);
        Time.timeScale = 1f;
        isPlaying = false;

        // Lepas RenderTexture agar tidak memory leak
        if (renderTexture != null)
        {
            videoDisplay.texture = null;
            videoPlayer.targetTexture = null;
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }
    }

    // ──────────────────────────────────────────
    // Helpers
    // ──────────────────────────────────────────

    private void PrepareRenderTexture(VideoClip clip)
    {
        // Buat RenderTexture sesuai resolusi asli video
        int w = (int)clip.width;
        int h = (int)clip.height;

        // Minimal 1x1 agar tidak error
        if (w <= 0) w = 1920;
        if (h <= 0) h = 1080;

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }

        renderTexture = new RenderTexture(w, h, 0);
        videoPlayer.targetTexture = renderTexture;
        videoDisplay.texture = renderTexture;
    }

    private void SetVisible(bool visible)
    {
        if (blackOverlay != null)
        {
            blackOverlay.gameObject.SetActive(visible);
            blackOverlay.blocksRaycasts = visible;
        }

        if (videoDisplay != null)
            videoDisplay.gameObject.SetActive(visible);

        if (skipHint != null)
            skipHint.SetActive(false);
    }

    private IEnumerator Fade(float fromAlpha, float toAlpha, float duration)
    {
        if (blackOverlay == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            blackOverlay.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            yield return null;
        }
        blackOverlay.alpha = toAlpha;
    }

    private void OnDestroy()
    {
        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }
    }
}
