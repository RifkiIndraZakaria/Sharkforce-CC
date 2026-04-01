using UnityEngine;

[CreateAssetMenu(fileName = "SlowEffect", menuName = "Game/Trash Effects/Slow")]
public class SlowEffect : TrashEffect
{
    [Header("Slow Settings")]
    public float slowDuration = 3f;
    [Range(0f, 1f)] public float speedMultiplier = 0.5f;
    public bool freezeRotation = false;
    public GameObject slowVFXPrefab;

    public override void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        var movement = targetObject.GetComponent<PlayerFollowMouse>();
        if (movement == null) return;

        var slowHandler = GetOrAddComponent<SlowEffectHandler>(targetObject);

        slowHandler.ApplySlow(this, movement);

        SpawnVFX(ResolveEffectPosition(targetObject, hitPoint), Quaternion.identity);
        PlaySFX();
    }
}
