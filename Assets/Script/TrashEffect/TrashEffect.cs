using UnityEngine;
using System.Collections.Generic;

public enum EffectTriggerType
{
    OnHit,      // Saat player dash/hit sampah
    OnDestroy,  // Saat sampah hancur
    OnProximity // Saat player dekat (radius)
}

public enum EffectTarget
{
    Player,
    Enemy,
    Self
}
public abstract class TrashEffect : ScriptableObject
{
    [Header("Trigger Settings")]
    public EffectTriggerType triggerType = EffectTriggerType.OnHit;
    public EffectTarget target = EffectTarget.Player;

    [Header("Visual Feedback")]
    public GameObject effectVFXPrefab;
    public AudioClip effectSFX;
    public float screenShakeDuration = 0.1f;
    public float screenShakeMagnitude = 0.1f;

    [Header("Cooldown")]
    public float effectCooldown = 0f;

    // Track cooldown per target
    private readonly Dictionary<GameObject, float> lastApplyTime = new Dictionary<GameObject, float>();

    // Abstract method yang harus diimplement setiap efek
    public abstract void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint);

    // Virtual method untuk cek kondisi efek bisa diapply
    public virtual bool CanApplyEffect(GameObject targetObject)
    {
        if (targetObject == null) return false;

        // Cek cooldown
        if (effectCooldown > 0f)
        {
            if (lastApplyTime.TryGetValue(targetObject, out float lastTime))
            {
                if (Time.time - lastTime < effectCooldown)
                    return false;
            }
        }

        // Cek apakah target punya health dan masih hidup
        var health = targetObject.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead)
            return false;

        return true;
    }

    // Helper untuk apply dengan cooldown tracking
    public void ApplyWithCooldown(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        if (!CanApplyEffect(targetObject)) return;

        // Update cooldown
        lastApplyTime[targetObject] = Time.time;

        // Apply effect
        ApplyEffect(targetObject, sourceObject, hitPoint);
    }

    // Helper untuk spawn VFX
    protected void SpawnVFX(Vector3 position, Quaternion rotation)
    {
        if (effectVFXPrefab != null)
            Instantiate(effectVFXPrefab, position, rotation);
    }

    protected Vector3 ResolveEffectPosition(GameObject targetObject, Vector3 hitPoint, float yOffset = 0f)
    {
        Vector3 basePosition = hitPoint != Vector3.zero
            ? hitPoint
            : targetObject != null
                ? targetObject.transform.position
                : Vector3.zero;

        return basePosition + Vector3.up * yOffset;
    }

    protected bool TryGetLivePlayerHealth(GameObject targetObject, out PlayerHealth playerHealth)
    {
        playerHealth = null;

        if (targetObject == null)
            return false;

        playerHealth = targetObject.GetComponent<PlayerHealth>();
        return playerHealth != null && !playerHealth.IsDead;
    }

    protected T GetOrAddComponent<T>(GameObject targetObject) where T : Component
    {
        if (targetObject == null)
            return null;

        if (targetObject.TryGetComponent<T>(out var existingComponent))
            return existingComponent;

        return targetObject.AddComponent<T>();
    }

    // Helper untuk play SFX
    protected void PlaySFX()
    {
        if (effectSFX != null)
            SoundManager.Instance?.PlaySFX(effectSFX);
    }

    // Helper untuk screen shake
    protected void ShakeScreen()
    {
        if (screenShakeDuration > 0 && screenShakeMagnitude > 0)
            CameraShake.Instance?.Shake(screenShakeDuration, screenShakeMagnitude);
    }
}
