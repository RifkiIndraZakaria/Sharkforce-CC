using UnityEngine;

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
        if (!TryGetLivePlayerHealth(targetObject, out _)) return;

        var poisonHandler = GetOrAddComponent<PoisonEffectHandler>(targetObject);

        poisonHandler.StartPoison(this, targetObject);

        SpawnVFX(ResolveEffectPosition(targetObject, hitPoint), Quaternion.identity);
        PlaySFX();
    }
}
