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
        if (isSpreadMode)
        {
            // --- POLA FASE 3: JARI KAKI AYAM (Bersamaan) ---
            // Sudut untuk 3 roket: Kiri (-25), Tengah (0), Kanan (+25)
            float[] angles = { -spreadAngle, 0f, spreadAngle };

            for (int i = 0; i < rocketCount; i++)
            {
                // Jika roketnya kebetulan diset lebih dari 3, sisanya ditembak lurus
                float angle = (i < angles.Length) ? angles[i] : 0f;
                SpawnRocket(playerTransform, angle);
            }

            yield return null; // Keluar bersamaan dalam 1 frame
        }
        else
        {
            // --- POLA FASE 1 & 2: BERURUTAN ---
            for (int i = 0; i < rocketCount; i++)
            {
                SpawnRocket(playerTransform, 0f);
                if (rocketCount > 1) yield return new WaitForSeconds(0.3f);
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