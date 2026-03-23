using UnityEngine;
using System.Collections;

public class BossMovement : MonoBehaviour
{
    [Header("Hovering")]
    [SerializeField] private float hoverAmplitude = 0.3f;
    [SerializeField] private float hoverSpeed = 0.8f;

    [Header("Patrol")]
    [SerializeField] private float patrolMinX = -100f;
    [SerializeField] private float patrolMaxX = 100f;
    [SerializeField] private float patrolSpeed = 4f;
    [SerializeField] private float patrolPauseMin = 10f;
    [SerializeField] private float patrolPauseMax = 20f;

    private Vector3 logicalPosition;
    private float hoverTimer = 0f;
    private bool isPatrolling = true;
    private bool movingToRight = true;
    private BossVisual bossVisual;

    // --- TAMBAHAN BARU: Variabel Pause ---
    private bool isPaused = false;

    private Coroutine patrolCoroutine;

    private void Start()
    {
        logicalPosition = transform.position;
        bossVisual = GetComponent<BossVisual>();
        patrolCoroutine = StartCoroutine(PatrolRoutine());
    }

    private void Update()
    {
        hoverTimer += Time.deltaTime * hoverSpeed;
        float hoverY = Mathf.Sin(hoverTimer) * hoverAmplitude;

        Vector3 visualPos = logicalPosition;
        visualPos.y += hoverY;
        transform.position = visualPos;
    }

    private IEnumerator PatrolRoutine()
    {
        movingToRight = logicalPosition.x < 0;

        while (isPatrolling)
        {
            // Tunggu jika sedang nyerang (anchor) -> Matikan mesin
            while (isPaused)
            {
                if (bossVisual != null) bossVisual.SetThrusterActive(false);
                yield return null;
            }

            float targetX = movingToRight ? patrolMaxX : patrolMinX;
            Vector3 targetPosition = new Vector3(targetX, logicalPosition.y, logicalPosition.z);

            // LOGIKA FLIP YANG LAMA DIHAPUS DARI SINI
            // if (movingToRight) transform.localScale = new Vector3(1f, 1f, 1f); 
            // else transform.localScale = new Vector3(-1f, 1f, 1f);

            // Gerak menuju target
            while (Vector3.Distance(logicalPosition, targetPosition) > 0.05f)
            {
                if (!isPaused)
                {
                    // --- SOLUSI BUG: LOGIKA FLIP DIPINDAHKAN KE SINI ---
                    // Bos akan selalu mengecek arah yang benar menuju target setiap detiknya
                    if (targetPosition.x > logicalPosition.x)
                    {
                        transform.localScale = new Vector3(-1f, 1f, 1f); // Hadap Kanan
                    }
                    else if (targetPosition.x < logicalPosition.x)
                    {
                        transform.localScale = new Vector3(1f, 1f, 1f); // Hadap Kiri
                    }
                    // ----------------------------------------------------

                    if (bossVisual != null) bossVisual.SetThrusterActive(true);

                    logicalPosition = Vector3.MoveTowards(
                        logicalPosition,
                        targetPosition,
                        patrolSpeed * Time.deltaTime
                    );
                }
                else
                {
                    // Jika tiba-tiba di-pause di tengah jalan
                    if (bossVisual != null) bossVisual.SetThrusterActive(false);
                }

                yield return null;
            }

            logicalPosition = targetPosition;
            movingToRight = !movingToRight;

            // Matikan mesin saat bos sedang jeda istirahat di ujung map
            if (bossVisual != null) bossVisual.SetThrusterActive(false);

            float pause = Random.Range(patrolPauseMin, patrolPauseMax);
            yield return new WaitForSeconds(pause);
        }
    }

    // --- FUNGSI BARU UNTUK DIPANGGIL DARI LUAR ---
    public void PausePatrol()
    {
        isPaused = true;
    }

    public void ResumePatrol()
    {
        isPaused = false;
    }

    public void StopPatrol()
    {
        isPatrolling = false;
        if (patrolCoroutine != null) StopCoroutine(patrolCoroutine);
    }

    // --- FUNGSI BARU UNTUK PINDAH KE TENGAH ---
    public IEnumerator MoveToCenterRoutine()
    {
        // 1. Hentikan patroli normal
        PausePatrol();

        // 2. Tentukan titik tengah (sumbu X = 0, Y dan Z tetap)
        Vector3 centerPosition = new Vector3(0f, logicalPosition.y, logicalPosition.z);

        // 3. Balik arah (flip) menghadap ke arah tengah
        if (centerPosition.x > logicalPosition.x)
        {
            transform.localScale = new Vector3(1f, 1f, 1f); // Hadap Kanan
        }
        else if (centerPosition.x < logicalPosition.x)
        {
            transform.localScale = new Vector3(-1f, 1f, 1f); // Hadap Kiri
        }

        // 4. Nyalakan mesin thruster
        if (bossVisual != null) bossVisual.SetThrusterActive(true);

        // 5. Bergerak menuju tengah (kita buat sedikit lebih cepat dari patroli biasa agar terasa agresif)
        float moveSpeed = patrolSpeed * 1.5f;

        while (Vector3.Distance(logicalPosition, centerPosition) > 0.05f)
        {
            logicalPosition = Vector3.MoveTowards(
                logicalPosition,
                centerPosition,
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }

        // 6. Pastikan posisi pas di tengah dan matikan mesin karena sudah sampai
        logicalPosition = centerPosition;
        if (bossVisual != null) bossVisual.SetThrusterActive(false);
    }
}