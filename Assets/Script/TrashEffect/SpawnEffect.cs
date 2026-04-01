using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "SpawnEffect", menuName = "Game/Trash Effects/Spawn")]
public class SpawnEffect : TrashEffect
{
    [Header("Spawn Settings")]
    public GameObject[] spawnPrefabs;
    public int spawnCount = 3;
    public float spawnRadius = 2f;
    public bool spawnOnHitPoint = true;
    public bool inheritVelocity = false;
    public float spawnDelay = 0f;
    public bool checkPlayerDead = true; // Jangan spawn jika player sudah mati

    public override void ApplyEffect(GameObject targetObject, GameObject sourceObject, Vector3 hitPoint)
    {
        if (checkPlayerDead)
        {
            var playerHealth = targetObject.GetComponent<PlayerHealth>();
            if (playerHealth != null && playerHealth.IsDead) return;
        }

        Vector3 spawnCenter = spawnOnHitPoint ? hitPoint : sourceObject.transform.position;

        if (spawnDelay > 0)
        {
            // Gunakan coroutine di source object
            var mono = sourceObject.GetComponent<MonoBehaviour>();
            if (mono != null)
                mono.StartCoroutine(DelayedSpawn(spawnCenter, targetObject));
            else
                DoSpawn(spawnCenter, targetObject);
        }
        else
        {
            DoSpawn(spawnCenter, targetObject);
        }

        SpawnVFX(spawnCenter, Quaternion.identity);
        PlaySFX();
    }

    private IEnumerator DelayedSpawn(Vector3 center, GameObject target)
    {
        yield return new WaitForSeconds(spawnDelay);

        // Cek lagi apakah player masih hidup
        if (checkPlayerDead && target != null)
        {
            var health = target.GetComponent<PlayerHealth>();
            if (health != null && health.IsDead) yield break;
        }

        DoSpawn(center, target);
    }

    private void DoSpawn(Vector3 center, GameObject target)
    {
        for (int i = 0; i < spawnCount; i++)
        {
            if (spawnPrefabs.Length == 0) break;

            GameObject prefab = spawnPrefabs[Random.Range(0, spawnPrefabs.Length)];
            if (prefab == null) continue;

            Vector2 randomOffset = Random.insideUnitCircle * spawnRadius;
            Vector3 spawnPos = center + new Vector3(randomOffset.x, randomOffset.y, 0f);

            GameObject spawned = Instantiate(prefab, spawnPos, Quaternion.identity);

            if (inheritVelocity && spawned.TryGetComponent<Rigidbody2D>(out var rb))
            {
                rb.linearVelocity = Random.insideUnitCircle * 3f;
            }
        }
    }
}