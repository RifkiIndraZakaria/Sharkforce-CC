using UnityEngine;
using System.Collections;

public class BossMovement : MonoBehaviour
{
    [Header("Hovering")]
    [SerializeField] private float hoverAmplitude = 0.3f;
    [SerializeField] private float hoverSpeed = 0.8f;
    [SerializeField] private float hoverOffset = 0f;

    [Header("Patrol")]
    [SerializeField] private float patrolMinX = -5f;
    [SerializeField] private float patrolMaxX = 5f;
    [SerializeField] private float patrolSpeed = 1.5f;
    [SerializeField] private float patrolPauseMin = 2f;
    [SerializeField] private float patrolPauseMax = 4f;

    private Vector3 startPosition;
    private float hoverTimer = 0f;
    private bool isPatrolling = true;
    private Coroutine patrolCoroutine;

    private void Start()
    {
        startPosition = transform.position;
        patrolCoroutine = StartCoroutine(PatrolRoutine());
    }

    private void Update()
    {
        // Hovering selalu aktif
        hoverTimer += Time.deltaTime * hoverSpeed;
        float hoverY = Mathf.Sin(hoverTimer) * hoverAmplitude;

        Vector3 pos = transform.position;
        pos.y = startPosition.y + hoverY;
        transform.position = pos;
    }

    private IEnumerator PatrolRoutine()
    {
        while (true)
        {
            // Pilih posisi target acak
            float targetX = Random.Range(patrolMinX, patrolMaxX);
            Vector3 target = new Vector3(targetX,
                             transform.position.y, 0f);

            // Gerak ke target
            while (Vector3.Distance(transform.position, target) > 0.1f)
            {
                startPosition = Vector3.MoveTowards(
                    new Vector3(startPosition.x, startPosition.y, 0f),
                    target, patrolSpeed * Time.deltaTime
                );
                yield return null;
            }

            // Pause sebelum patrol berikutnya
            float pause = Random.Range(patrolPauseMin, patrolPauseMax);
            yield return new WaitForSeconds(pause);
        }
    }

    public void StopPatrol()
    {
        isPatrolling = false;
        if (patrolCoroutine != null)
            StopCoroutine(patrolCoroutine);
    }
}