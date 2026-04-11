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
    [SerializeField] private AudioSource loopingSfxSource;

    [Header("World SFX Defaults")]
    [SerializeField] private AudioMixerGroup sfxOutputGroup;
    [SerializeField, Range(0f, 1f)] private float worldSfxSpatialBlend = 1f;
    [SerializeField] private float worldSfxMinDistance = 2f;
    [SerializeField] private float worldSfxMaxDistance = 12f;
    [SerializeField] private AudioRolloffMode worldSfxRolloffMode = AudioRolloffMode.Linear;

    private const string MUSIC_KEY = "MusicVolume";
    private const string SFX_KEY = "SFXVolume";

    public float MusicVolume { get; private set; }
    public float SFXVolume { get; private set; }

    // Track musik yang sedang diputar
    private AudioClip currentMusicClip = null;
    private Transform loopingSfxFollowTarget;
    private Vector3? loopingSfxWorldPosition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        ResolveAudioMixerReferences();
        LoadSettings();
    }

    private void LoadSettings()
    {
        MusicVolume = PlayerPrefs.GetFloat(MUSIC_KEY, 1f);
        SFXVolume = PlayerPrefs.GetFloat(SFX_KEY, 1f);
        ApplyMusicVolume(MusicVolume);
        ApplySFXVolume(SFXVolume);
    }

    private void Update()
    {
        UpdateLoopingSfxPosition();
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

    public void PlayWorldSFX(
        AudioClip clip,
        Vector3 position,
        float volumeScale = 1f,
        float? minDistance = null,
        float? maxDistance = null,
        float? spatialBlend = null)
    {
        if (clip == null) return;

        position = GetAdjustedWorldSfxPosition(position);

        GameObject tempAudioObject = new GameObject($"WorldSFX_{clip.name}");
        tempAudioObject.transform.position = position;

        AudioSource tempSource = tempAudioObject.AddComponent<AudioSource>();
        tempSource.clip = clip;
        tempSource.outputAudioMixerGroup = GetSfxOutputGroup();
        tempSource.volume = Mathf.Clamp01(SFXVolume * volumeScale);
        tempSource.spatialBlend = Mathf.Clamp01(spatialBlend ?? worldSfxSpatialBlend);
        tempSource.minDistance = Mathf.Max(0.01f, minDistance ?? worldSfxMinDistance);
        tempSource.maxDistance = Mathf.Max(tempSource.minDistance, maxDistance ?? worldSfxMaxDistance);
        tempSource.rolloffMode = worldSfxRolloffMode;
        tempSource.dopplerLevel = 0f;
        tempSource.loop = false;
        tempSource.Play();

        Destroy(tempAudioObject, clip.length + 0.1f);
    }

    public void PlayLoopingSFX(AudioClip clip)
    {
        PlayLoopingSFX(clip, (Vector3?)null, null, null, null, null);
    }

    public void PlayLoopingSFX(
        AudioClip clip,
        Transform followTarget,
        float? minDistance = null,
        float? maxDistance = null,
        float? spatialBlend = null)
    {
        Vector3? worldPosition = followTarget != null ? followTarget.position : null;
        PlayLoopingSFX(clip, worldPosition, minDistance, maxDistance, spatialBlend, followTarget);
    }

    public void PlayLoopingSFX(
        AudioClip clip,
        Vector3? worldPosition,
        float? minDistance = null,
        float? maxDistance = null,
        float? spatialBlend = null)
    {
        PlayLoopingSFX(clip, worldPosition, minDistance, maxDistance, spatialBlend, null);
    }

    private void PlayLoopingSFX(
        AudioClip clip,
        Vector3? worldPosition,
        float? minDistance,
        float? maxDistance,
        float? spatialBlend,
        Transform followTarget)
    {
        if (clip == null || loopingSfxSource == null)
            return;

        if (loopingSfxSource.isPlaying && loopingSfxSource.clip == clip)
        {
            ApplyLoopingSfxSpatialSettings(worldPosition, minDistance, maxDistance, spatialBlend, followTarget);
            return;
        }

        loopingSfxSource.Stop();
        loopingSfxSource.clip = clip;
        loopingSfxSource.loop = true;
        loopingSfxSource.volume = SFXVolume;
        ApplyLoopingSfxSpatialSettings(worldPosition, minDistance, maxDistance, spatialBlend, followTarget);
        loopingSfxSource.Play();
    }

    public void StopLoopingSFX(float fadeDuration = 0f)
    {
        if (loopingSfxSource == null)
            return;

        if (!loopingSfxSource.isPlaying && loopingSfxSource.clip == null)
            return;

        StopCoroutine(nameof(FadeOutLoopingSFX));

        if (fadeDuration <= 0f)
        {
            loopingSfxSource.Stop();
            loopingSfxSource.clip = null;
            loopingSfxSource.loop = false;
            loopingSfxSource.volume = SFXVolume;
            ClearLoopingSfxTracking();
            return;
        }

        StartCoroutine(FadeOutLoopingSFX(fadeDuration));
    }

    public void PauseLoopingSFX()
    {
        if (loopingSfxSource == null || !loopingSfxSource.isPlaying)
            return;

        loopingSfxSource.Pause();
    }

    public void ResumeLoopingSFX()
    {
        if (loopingSfxSource == null)
            return;

        if (loopingSfxSource.clip == null)
            return;

        if (loopingSfxSource.isPlaying)
            return;

        loopingSfxSource.UnPause();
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

        if (loopingSfxSource != null && loopingSfxSource.clip != null)
            loopingSfxSource.volume = value;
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

    private IEnumerator FadeOutLoopingSFX(float duration)
    {
        float startVolume = loopingSfxSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            loopingSfxSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        loopingSfxSource.Stop();
        loopingSfxSource.clip = null;
        loopingSfxSource.loop = false;
        loopingSfxSource.volume = SFXVolume;
        ClearLoopingSfxTracking();
    }

    public AudioClip GetCurrentMusic()
    {
        return currentMusicClip;
    }

    private void ApplyLoopingSfxSpatialSettings(
        Vector3? worldPosition,
        float? minDistance,
        float? maxDistance,
        float? spatialBlend,
        Transform followTarget)
    {
        loopingSfxFollowTarget = followTarget;
        loopingSfxWorldPosition = worldPosition;
        loopingSfxSource.outputAudioMixerGroup = GetSfxOutputGroup();
        loopingSfxSource.spatialBlend = Mathf.Clamp01(spatialBlend ?? (worldPosition.HasValue || followTarget != null ? worldSfxSpatialBlend : 0f));
        loopingSfxSource.minDistance = Mathf.Max(0.01f, minDistance ?? worldSfxMinDistance);
        loopingSfxSource.maxDistance = Mathf.Max(loopingSfxSource.minDistance, maxDistance ?? worldSfxMaxDistance);
        loopingSfxSource.rolloffMode = worldSfxRolloffMode;
        loopingSfxSource.dopplerLevel = 0f;
        UpdateLoopingSfxPosition();
    }

    private void UpdateLoopingSfxPosition()
    {
        if (loopingSfxSource == null)
            return;

        if (loopingSfxFollowTarget != null)
        {
            loopingSfxSource.transform.position = GetAdjustedWorldSfxPosition(loopingSfxFollowTarget.position);
            return;
        }

        if (loopingSfxWorldPosition.HasValue)
            loopingSfxSource.transform.position = GetAdjustedWorldSfxPosition(loopingSfxWorldPosition.Value);
    }

    private void ClearLoopingSfxTracking()
    {
        loopingSfxFollowTarget = null;
        loopingSfxWorldPosition = null;
        if (loopingSfxSource != null)
            loopingSfxSource.spatialBlend = 0f;
    }

    private Vector3 GetAdjustedWorldSfxPosition(Vector3 position)
    {
        AudioListener listener = FindFirstObjectByType<AudioListener>();
        if (listener != null)
            position.z = listener.transform.position.z;

        return position;
    }

    private void ResolveAudioMixerReferences()
    {
        if (sfxOutputGroup == null)
        {
            sfxOutputGroup = sfxSource != null
                ? sfxSource.outputAudioMixerGroup
                : loopingSfxSource != null
                    ? loopingSfxSource.outputAudioMixerGroup
                    : null;
        }
    }

    private AudioMixerGroup GetSfxOutputGroup()
    {
        if (sfxOutputGroup != null)
            return sfxOutputGroup;

        if (sfxSource != null && sfxSource.outputAudioMixerGroup != null)
            return sfxSource.outputAudioMixerGroup;

        if (loopingSfxSource != null && loopingSfxSource.outputAudioMixerGroup != null)
            return loopingSfxSource.outputAudioMixerGroup;

        return null;
    }
}
