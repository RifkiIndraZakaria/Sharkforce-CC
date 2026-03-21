using UnityEngine;

public class Music : MonoBehaviour
{
    [SerializeField] private AudioClip musicClip;
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] private bool forceRestart = false;
    // forceRestart = false → lanjutkan kalau musik sama
    // forceRestart = true  → selalu mulai dari awal

    private void Start()
    {
        if (musicClip == null)
        {
            // Tidak ada musik di scene ini → stop musik
            SoundManager.Instance?.StopMusic(fadeDuration);
            return;
        }

        SoundManager.Instance?.PlayMusic(musicClip, fadeDuration, forceRestart);
    }
}
