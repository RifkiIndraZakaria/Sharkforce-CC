using UnityEngine;
using System.Collections;

public class BossAttackRocket : MonoBehaviour
{
    [SerializeField] private GameObject rocketPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float lockDelay = 0.5f;
    [SerializeField] private float rocketSpeed = 6f;
    [SerializeField] private float rocketDamage = 15f;
    [SerializeField] private int rocketCount = 1;

    [Header("Spread Mode (Phase 3)")]
    [SerializeField] private float spreadAngle = 25f; // Jarak mekar jari ayam (dalam derajat)
    private bool isSpreadMode = false;

    public IEnumerator ExecuteAttack(Transform playerTransform)
    {
        // Tampilkan warning di arah spawn point
        WarningIndicator warning = WarningIndicatorManager.Instance?
            .ShowWarningAtPosition(spawnPoint.position,
            new Color(1f, 0.3f, 0.1f));

        // Tunggu sebentar sebelum tembak
        yield return new WaitForSeconds(lockDelay);

        // Sembunyikan warning saat roket keluar
        WarningIndicatorManager.Instance?.HideWarning(warning);

        // Tembak roket — kode yang sudah ada
        if (isSpreadMode)
        {
            float[] angles = { -spreadAngle, 0f, spreadAngle };
            for (int i = 0; i < rocketCount; i++)
            {
                float angle = (i < angles.Length) ? angles[i] : 0f;
                SpawnRocket(playerTransform, angle);
            }
            yield return null;
        }
        else
        {
            for (int i = 0; i < rocketCount; i++)
            {
                SpawnRocket(playerTransform, 0f);
                if (rocketCount > 1)
                    yield return new WaitForSeconds(0.3f);
            }
        }
    }

    private void SpawnRocket(Transform target, float angleOffset)
    {
        if (rocketPrefab == null) return;

        GameObject rocket = Instantiate(rocketPrefab, spawnPoint.position, Quaternion.identity);
        BossRocket rocketScript = rocket.GetComponent<BossRocket>();

        if (rocketScript != null)
        {
            // Kirimkan angleOffset ke dalam roket
            rocketScript.Initialize(target, lockDelay, rocketSpeed, rocketDamage, angleOffset);
        }
    }

    // Fungsi untuk dipanggil oleh BossManager
    public void SetRocketCount(int count)
    {
        rocketCount = count;
    }

    public void SetSpreadMode(bool spread)
    {
        isSpreadMode = spread;
    }
}