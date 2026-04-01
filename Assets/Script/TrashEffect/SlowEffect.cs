using UnityEngine;
using System.Collections;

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

        var slowHandler = targetObject.GetComponent<SlowEffectHandler>();
        if (slowHandler == null)
            slowHandler = targetObject.gameObject.AddComponent<SlowEffectHandler>();

        // Apply atau refresh slow
        slowHandler.ApplySlow(this, movement, targetObject);

        SpawnVFX(hitPoint != Vector3.zero ? hitPoint : targetObject.transform.position, Quaternion.identity);
        PlaySFX();

    }
}

public class SlowEffectHandler : MonoBehaviour
{
    private Coroutine slowCoroutine;
    private float originalSpeed;
    private GameObject activeVFX;
    private PlayerFollowMouse movement;

    public void ApplySlow(SlowEffect effect, PlayerFollowMouse move, GameObject target)
    {
        movement = move;

        // Reset existing slow
        if (slowCoroutine != null)
        {
            StopCoroutine(slowCoroutine);
            RestoreSpeed();
        }

        // Simpan original speed jika belum
        if (originalSpeed == 0f)
            originalSpeed = movement.maxSpeed;

        // Apply slow
        movement.maxSpeed = originalSpeed * effect.speedMultiplier;

        // Spawn VFX
        if (effect.slowVFXPrefab != null && activeVFX == null)
        {
            activeVFX = Instantiate(effect.slowVFXPrefab, transform);
            activeVFX.transform.localPosition = Vector3.zero;
        }

        slowCoroutine = StartCoroutine(SlowRoutine(effect.slowDuration));
    }

    private IEnumerator SlowRoutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        RestoreSpeed();
    }

    private void RestoreSpeed()
    {
        if (movement != null && originalSpeed > 0f)
            movement.maxSpeed = originalSpeed;

        if (activeVFX != null)
        {
            Destroy(activeVFX);
            activeVFX = null;
        }

        slowCoroutine = null;
    }

    private void OnDestroy()
    {
        if (slowCoroutine != null)
            StopCoroutine(slowCoroutine);
        RestoreSpeed();
    }
}