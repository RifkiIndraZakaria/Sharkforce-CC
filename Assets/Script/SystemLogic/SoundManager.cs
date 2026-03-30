using UnityEngine;
using UnityEngine.Audio;
using System.Collections;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    private const string MUSIC_KEY = "MusicVolume";
    private const string SFX_KEY = "SFXVolume";

    public float MusicVolume { get; private set; }
    public float SFXVolume { get; private set; }

    // Track musik yang sedang diputar
    private AudioClip currentMusicClip = null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadSettings();
    }

    private void LoadSettings()
    {
        MusicVolume = PlayerPrefs.GetFloat(MUSIC_KEY, 1f);
        SFXVolume = PlayerPrefs.GetFloat(SFX_KEY, 1f);
        ApplyMusicVolume(MusicVolume);
        ApplySFXVolume(SFXVolume);
    }

    //Play musik — kalau clip sama, lanjutkan tanpa restart
    public void PlayMusic(AudioClip clip, float fadeDuration = 1f, bool forceRestart = false)
    {
        if (clip == null) return;

        // Kalau musik sama dan sedang diputar → lanjutkan saja
        if (!forceRestart && currentMusicClip == clip && musicSource.isPlaying)
        {
            //Debug.Log($"Musik '{clip.name}' dilanjutkan");
            return;
        }

        // Kalau musik berbeda → fade dan ganti
        StopAllCoroutines();
        StartCoroutine(FadeMusic(clip, fadeDuration));
    }

    // Stop musik dengan fade out
    public void StopMusic(float fadeDuration = 1f)
    {
        StopAllCoroutines();
        StartCoroutine(FadeOutAndStop(fadeDuration));
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, SFXVolume);
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        ApplyMusicVolume(MusicVolume);
        PlayerPrefs.SetFloat(MUSIC_KEY, MusicVolume);
        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float value)
    {
        SFXVolume = Mathf.Clamp01(value);
        ApplySFXVolume(SFXVolume);
        PlayerPrefs.SetFloat(SFX_KEY, SFXVolume);
        PlayerPrefs.Save();
    }

    private void ApplyMusicVolume(float value)
    {
        float db = value > 0.001f ? Mathf.Log10(value) * 20f : -80f;
        audioMixer.SetFloat("MusicVolume", db);
        musicSource.volume = value;
    }

    private void ApplySFXVolume(float value)
    {
        float db = value > 0.001f ? Mathf.Log10(value) * 20f : -80f;
        audioMixer.SetFloat("SFXVolume", db);
        sfxSource.volume = value;
    }

    private IEnumerator FadeMusic(AudioClip newClip, float duration)
    {
        // Fade out musik lama kalau ada
        if (musicSource.isPlaying)
        {
            float startVolume = musicSource.volume;
            float elapsed = 0f;
            float halfDur = duration / 2f;

            while (elapsed < halfDur)
            {
                elapsed += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVolume, 0f,
                                      elapsed / halfDur);
                yield return null;
            }
        }

        // Ganti clip
        currentMusicClip = newClip;
        musicSource.clip = newClip;
        musicSource.loop = true;
        musicSource.Play();

        // Fade in
        float e = 0f;
        float fadeIn = duration / 2f;
        while (e < fadeIn)
        {
            e += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(0f, MusicVolume, e / fadeIn);
            yield return null;
        }

        musicSource.volume = MusicVolume;
    }

    private IEnumerator FadeOutAndStop(float duration)
    {
        float startVolume = musicSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        musicSource.Stop();
        musicSource.volume = MusicVolume;
        currentMusicClip = null;
    }

    public AudioClip GetCurrentMusic()
    {
        return currentMusicClip;
    }
}
