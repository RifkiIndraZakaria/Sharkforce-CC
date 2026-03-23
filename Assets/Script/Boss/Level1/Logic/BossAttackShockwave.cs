using UnityEngine;
using System.Collections;

public class BossAttackShockwave : MonoBehaviour
{
    [SerializeField] private GameObject shockwaveRingPrefab;
    [SerializeField] private BossCore bossCore;
    [SerializeField] private BossVisual bossVisual;
    [SerializeField] private float chargeDuration = 1.5f;
    [SerializeField] private float damage = 25f;
    [SerializeField] private float expandSpeed = 5f;

    private bool isCharging = false;

    public IEnumerator ExecuteAttack()
    {
        // 1. Core menjadi vulnerable saat charging
        isCharging = true;
        bossCore.SetVulnerable(true);

        // 2. Animasi charging
        StartCoroutine(bossVisual.CoreCharging(chargeDuration));

        // 3. Tunggu — player bisa interrupt dengan dash ke core
        float elapsed = 0f;
        while (isCharging && elapsed < chargeDuration)
        {
            elapsed += Time.deltaTime;

            // Cek apakah player berhasil interrupt (core di-dash)
            // BossHealth akan berkurang jika core di-dash
            yield return null;
        }

        bossCore.SetVulnerable(false);

        // 4. Kalau tidak di-interrupt, lepaskan shockwave
        if (isCharging)
            yield return StartCoroutine(ReleaseShockwave());

        isCharging = false;
    }

    // Dipanggil dari BossManager saat core di-dash saat charging
    public void InterruptAttack()
    {
        isCharging = false;
    }

    private IEnumerator ReleaseShockwave()
    {
        CameraShake.Instance?.Shake(0.5f, 0.4f);

        if (shockwaveRingPrefab == null) yield break;

        GameObject ring = Instantiate(shockwaveRingPrefab,
                          transform.position, Quaternion.identity);

        float elapsed = 0f;
        float maxScale = 20f;
        float duration = maxScale / expandSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float scale = Mathf.Lerp(0f, maxScale,
                          elapsed / duration);
            ring.transform.localScale = Vector3.one * scale;

            yield return null;
        }

        Destroy(ring);
    }
}