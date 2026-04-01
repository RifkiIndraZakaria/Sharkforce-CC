using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "PoisonEffect", menuName = "Game/Trash Effects/Poison")]
public class PoisonEffect : TrashEffect
{
    [Header("Poison Settings")]
    public float totalDamage = 15f;
    public float duration = 5f;
    public float tickInterval = 1f;
    public Color poisonTint = new Color(0.2f, 0.8f, 0.2f, 1f);
    public GameObject poisonVFXPrefab; // VFX yang attach ke player

    public override void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        var playerHealth = targetObject.GetComponent<PlayerHealth>();
        if (playerHealth == null || playerHealth.IsDead) return;

        // Cek apakah sudah ada poison handler
        var poisonHandler = targetObject.GetComponent<PoisonEffectHandler>();
        if (poisonHandler == null)
            poisonHandler = targetObject.gameObject.AddComponent<PoisonEffectHandler>();

        // Start atau refresh poison
        poisonHandler.StartPoison(this, targetObject);

        SpawnVFX(hitPoint != Vector3.zero ? hitPoint : targetObject.transform.position, Quaternion.identity);
        PlaySFX();
    }
}

// Helper component untuk handle poison DOT
public class PoisonEffectHandler : MonoBehaviour
{
    private Coroutine poisonCoroutine;
    private SpriteRenderer[] spriteRenderers;
    private Color[] originalColors;
    private GameObject activeVFX;
    private PoisonEffect currentEffect;

    public void StartPoison(PoisonEffect effect, GameObject target)
    {
        // Refresh jika sudah ada poison
        if (poisonCoroutine != null)
        {
            StopCoroutine(poisonCoroutine);
            Cleanup();
        }

        currentEffect = effect;
        poisonCoroutine = StartCoroutine(PoisonRoutine(effect, target));
    }

    private IEnumerator PoisonRoutine(PoisonEffect effect, GameObject target)
    {
        var playerHealth = target.GetComponent<PlayerHealth>();
        if (playerHealth == null) yield break;

        int tickCount = Mathf.FloorToInt(effect.duration / effect.tickInterval);
        float damagePerTick = effect.totalDamage / tickCount;

        // Apply visual tint
        ApplyTint(effect.poisonTint);

        // Spawn attached VFX
        if (effect.poisonVFXPrefab != null && activeVFX == null)
        {
            activeVFX = Instantiate(effect.poisonVFXPrefab, transform);
            activeVFX.transform.localPosition = Vector3.up * 0.5f;
        }

        for (int i = 0; i < tickCount; i++)
        {
            yield return new WaitForSeconds(effect.tickInterval);

            // Cek apakah player masih hidup
            if (playerHealth == null || playerHealth.IsDead) break;

            // Apply damage
            playerHealth.TakeDamage(damagePerTick, DeathCause.Drowning);

            // Spawn tick VFX
            if (effect.effectVFXPrefab != null)
                Instantiate(effect.effectVFXPrefab, transform.position, Quaternion.identity);
        }

        Cleanup();
        poisonCoroutine = null;
    }

    private void ApplyTint(Color tint)
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                originalColors[i] = spriteRenderers[i].color;
                spriteRenderers[i].color = Color.Lerp(originalColors[i], tint, 0.4f);
            }
        }
    }

    private void Cleanup()
    {
        // Restore colors
        if (spriteRenderers != null && originalColors != null)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                    spriteRenderers[i].color = originalColors[i];
            }
        }

        // Destroy VFX
        if (activeVFX != null)
        {
            Destroy(activeVFX);
            activeVFX = null;
        }
    }

    private void OnDestroy()
    {
        if (poisonCoroutine != null)
            StopCoroutine(poisonCoroutine);
        Cleanup();
    }
}