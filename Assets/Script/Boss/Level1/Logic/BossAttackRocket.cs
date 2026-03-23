using UnityEngine;
using System.Collections;

public class BossAttackRocket : MonoBehaviour
{
    [SerializeField] private GameObject rocketPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float lockDelay = 0.5f;  // diam sebelum kejar
    [SerializeField] private float rocketSpeed = 6f;
    [SerializeField] private float rocketDamage = 15f;
    [SerializeField] private int rocketCount = 1;     // fase 3 bisa lebih

    public IEnumerator ExecuteAttack(Transform playerTransform)
    {
        for (int i = 0; i < rocketCount; i++)
        {
            SpawnRocket(playerTransform);
            if (rocketCount > 1)
                yield return new WaitForSeconds(0.3f);
        }
    }

    private void SpawnRocket(Transform target)
    {
        if (rocketPrefab == null) return;

        GameObject rocket = Instantiate(rocketPrefab,
                            spawnPoint.position,
                            Quaternion.identity);

        BossRocket rocketScript = rocket.GetComponent<BossRocket>();
        if (rocketScript != null)
            rocketScript.Initialize(target, lockDelay,
                                    rocketSpeed, rocketDamage);
    }
}