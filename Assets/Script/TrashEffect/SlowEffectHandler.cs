using System.Collections;
using UnityEngine;

public class SlowEffectHandler : TimedTrashEffectHandler
{
    private float originalSpeed;
    private PlayerFollowMouse movement;

    public void ApplySlow(SlowEffect effect, PlayerFollowMouse move)
    {
        movement = move;

        if (movement == null)
            return;

        if (originalSpeed <= 0f)
            originalSpeed = movement.maxSpeed;

        RestartRoutine(SlowRoutine(effect.slowDuration));
        movement.SetMaxSpeed(
            originalSpeed * effect.speedMultiplier,
            "SlowEffectHandler.ApplySlow",
            $"original={originalSpeed:F2}, multiplier={effect.speedMultiplier:F2}, duration={effect.slowDuration:F2}"
        );
        SpawnAttachedVfx(effect.slowVFXPrefab, Vector3.zero);
    }

    protected override void CleanupEffectState()
    {
        if (movement != null && originalSpeed > 0f)
            movement.SetMaxSpeed(originalSpeed, "SlowEffectHandler.CleanupEffectState", "restore original speed");

        base.CleanupEffectState();
    }

    private IEnumerator SlowRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
    }
}
