using System.Collections;
using UnityEngine;

public abstract class TimedTrashEffectHandler : MonoBehaviour
{
    private Coroutine activeRoutine;
    protected GameObject activeVfx;

    protected void RestartRoutine(IEnumerator routine)
    {
        StopActiveRoutine();
        CleanupEffectState();
        activeRoutine = StartCoroutine(RunRoutine(routine));
    }

    protected void SpawnAttachedVfx(GameObject vfxPrefab, Vector3 localPosition)
    {
        if (vfxPrefab == null || activeVfx != null)
            return;

        activeVfx = Instantiate(vfxPrefab, transform);
        activeVfx.transform.localPosition = localPosition;
    }

    protected virtual void CleanupEffectState()
    {
        if (activeVfx == null)
            return;

        Destroy(activeVfx);
        activeVfx = null;
    }

    private IEnumerator RunRoutine(IEnumerator routine)
    {
        yield return StartCoroutine(routine);
        activeRoutine = null;
        CleanupEffectState();
    }

    private void StopActiveRoutine()
    {
        if (activeRoutine == null)
            return;

        StopCoroutine(activeRoutine);
        activeRoutine = null;
    }

    protected virtual void OnDestroy()
    {
        StopActiveRoutine();
        CleanupEffectState();
    }
}
