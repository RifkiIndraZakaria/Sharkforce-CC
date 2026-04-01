using UnityEngine;

[CreateAssetMenu(fileName = "StunEffect", menuName = "Game/Trash Effects/Stun")]
public class StunEffect : TrashEffect
{
    [Header("Stun Settings")]
    public float stunDuration = 1f;
    public bool stopDash = true;
    public GameObject stunVFXPrefab;

    public override void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        var playerStun = targetObject.GetComponent<PlayerStun>();
        if (playerStun == null)
        {
            Debug.LogWarning($"[StunEffect] Target {targetObject.name} tidak punya PlayerStun component!");
            return;
        }

        // Gunakan PlayerStun yang sudah ada
        playerStun.ApplyStun(stunDuration);

        SpawnVFX(ResolveEffectPosition(targetObject, hitPoint, 0.5f), Quaternion.identity);
        PlaySFX();
        ShakeScreen();
    }
}
