using System.Collections;
using UnityEngine;

public class PoisonEffectHandler : TimedTrashEffectHandler
{
    private SpriteRenderer[] spriteRenderers;
    private Color[] originalColors;

    public void StartPoison(PoisonEffect effect, GameObject target)
    {
        RestartRoutine(PoisonRoutine(effect, target));
    }

    protected override void CleanupEffectState()
    {
        if (spriteRenderers != null && originalColors != null)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                    spriteRenderers[i].color = originalColors[i];
            }
        }

        base.CleanupEffectState();
    }

    private IEnumerator PoisonRoutine(PoisonEffect effect, GameObject target)
    {
        if (!target.TryGetComponent<PlayerHealth>(out var playerHealth) || playerHealth.IsDead)
            yield break;

        int tickCount = Mathf.Max(1, Mathf.FloorToInt(effect.duration / effect.tickInterval));
        float damagePerTick = effect.totalDamage / tickCount;

        ApplyTint(effect.poisonTint);
        SpawnAttachedVfx(effect.poisonVFXPrefab, Vector3.up * 0.5f);

        for (int i = 0; i < tickCount; i++)
        {
            yield return new WaitForSeconds(effect.tickInterval);

            if (playerHealth == null || playerHealth.IsDead)
                yield break;

            playerHealth.TakeDamage(damagePerTick, DeathCause.Drowning);

            if (effect.effectVFXPrefab != null)
                Instantiate(effect.effectVFXPrefab, transform.position, Quaternion.identity);
        }
    }

    private void ApplyTint(Color tint)
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] == null)
                continue;

            originalColors[i] = spriteRenderers[i].color;
            spriteRenderers[i].color = Color.Lerp(originalColors[i], tint, 0.4f);
        }
    }
}
