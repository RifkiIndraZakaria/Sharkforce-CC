using UnityEngine;

public partial class DestructibleObject
{
    private bool CanProcessDamage(int damageAmount)
    {
        return !isDestroyed && damageAmount > 0;
    }

    private void PlayHitFeedback()
    {
        StartCoroutine(FlashEffect());

        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);

        shakeCoroutine = StartCoroutine(ShakeEffect());

        if (data.hitParticlePrefab != null)
            Instantiate(data.hitParticlePrefab, transform.position, Quaternion.identity);

        PlayConfiguredSfx(data.hitSound);
    }

    private void PlayImpactFeedback()
    {
        StartCoroutine(ImpactFlashEffect());

        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);

        shakeCoroutine = StartCoroutine(ImpactShakeEffect());
    }

    private void SetWaterState(bool inWater)
    {
        isInWater = inWater;

        if (inWater)
            StartSinking();
        else
            StopSinking();
    }

    private void StopAmbientEffects()
    {
        if (bubbleCoroutine != null)
            StopCoroutine(bubbleCoroutine);

        if (activeBubbleParticle != null)
            Destroy(activeBubbleParticle);

        if (proximityCoroutine != null)
            StopCoroutine(proximityCoroutine);
    }

    private void PlayConfiguredSfx(AudioClip clip, Vector3? worldPosition = null)
    {
        if (clip == null || SoundManager.Instance == null)
            return;

        if (!useDistanceBasedSfx)
        {
            SoundManager.Instance.PlaySFX(clip);
            return;
        }

        SoundManager.Instance.PlayWorldSFX(
            clip,
            worldPosition ?? transform.position,
            1f,
            sfxMinDistance,
            sfxMaxDistance);
    }
}
