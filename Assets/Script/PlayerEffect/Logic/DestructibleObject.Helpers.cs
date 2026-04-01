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

        SoundManager.Instance?.PlaySFX(data.hitSound);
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
}
