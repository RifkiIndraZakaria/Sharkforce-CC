using UnityEngine;
using System.Collections;

public class BossMovement : MonoBehaviour
{
    // Tambahkan ini di deretan variabel private kamu
    public bool IsMoving { get; private set; }

    [Header("Hovering")]
    [SerializeField] private float hoverAmplitude = 0.3f;
    [SerializeField] private float hoverSpeed = 0.8f;

    [Header("Patrol")]
    [SerializeField] private float patrolMinX = -25f;
    [SerializeField] private float patrolMaxX = 25f;
    [SerializeField] private float patrolSpeed = 3f;
    [SerializeField] private float patrolPauseMin = 2f;
    [SerializeField] private float patrolPauseMax = 4f;

    [Header("Movement Audio")]
    [SerializeField] private AudioClip movementSfx;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float movementSfxMinDistance = 4f;
    [SerializeField] private float movementSfxMaxDistance = 24f;
    [SerializeField] private float movementSfxInterval = 0.45f;

    // --- TAMBAHAN BARU: Jarak & Goyangan Kamera ---
    [Header("Proximity Camera Shake")]
    [Tooltip("Masukkan target (Player) di sini, atau biarkan kosong agar dicari otomatis via tag 'Player'")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float maxShakeDistance = 15f;    // Jarak maksimal di mana getaran mulai terasa
    [SerializeField] private float maxShakeIntensity = 0.5f;  // Kekuatan getaran paling kuat (saat sangat dekat)
    [SerializeField] private float shakeDuration = 0.15f;     // Durasi setiap getaran kecil
    [SerializeField] private float shakeInterval = 0.2f;      // Jeda antar getaran saat bos bergerak

    private float shakeTimer = 0f;
    private Vector3 logicalPosition;
    private float hoverTimer = 0f;
    private bool isPatrolling = true;
    private bool movingToRight = true;
    private BossVisual bossVisual;
    private int pauseRequestCount = 0;
    private Coroutine patrolCoroutine;
    private bool isMovementSfxPlaying = false;

    private bool IsPaused => pauseRequestCount > 0;

    private void Start()
    {
        logicalPosition = transform.position;
        bossVisual = GetComponent<BossVisual>();

        // Mencari Player secara otomatis jika belum dimasukkan di Inspector
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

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
            // 1. Tunggu kalau sedang di-pause oleh serangan lain
            while (IsPaused)
            {
                if (bossVisual != null) bossVisual.SetThrusterActive(false);
                IsMoving = false;
                StopMovementSfx();
                yield return null;
            }

            // 2. Tentukan target X (Kanan atau Kiri)
            float targetX = movingToRight ? patrolMaxX : patrolMinX;

            // 3. LOOP BERGERAK (PERBAIKAN: Hanya cek selisih jarak di sumbu X saja)
            while (Mathf.Abs(logicalPosition.x - targetX) > 0.05f)
            {
                if (!IsPaused)
                {
                    IsMoving = true;

                    if (targetX > logicalPosition.x)
                        transform.localScale = new Vector3(-1f, 1f, 1f);
                    else
                        transform.localScale = new Vector3(1f, 1f, 1f);

                    if (bossVisual != null) bossVisual.SetThrusterActive(true);

                    HandleMovementCameraShake();
                    HandleMovementSfx();

                    // PERBAIKAN: Gunakan Mathf.MoveTowards hanya untuk sumbu X
                    logicalPosition.x = Mathf.MoveTowards(logicalPosition.x, targetX, patrolSpeed * Time.deltaTime);
                }
                else
                {
                    IsMoving = false;
                    if (bossVisual != null) bossVisual.SetThrusterActive(false);
                    StopMovementSfx();
                }

                yield return null;
            }

            // 4. KETIKA SUDAH SAMPAI DI UJUNG
            IsMoving = false;
            StopMovementSfx();
            logicalPosition.x = targetX; // Posisikan tepat di ujung agar rapi

            if (bossVisual != null) bossVisual.SetThrusterActive(false);

            // 5. LANGSUNG BALIK BADAN
            movingToRight = !movingToRight;
            if (movingToRight)
                transform.localScale = new Vector3(-1f, 1f, 1f);
            else
                transform.localScale = new Vector3(1f, 1f, 1f);

            // 6. ISTIRAHAT SEJENAK
            float pause = Random.Range(patrolPauseMin, patrolPauseMax);

            // Log ini akan muncul di Console agar kamu tahu boss tidak nge-bug, tapi sedang menunggu
            //Debug.Log($"<color=cyan>Boss sampai ujung arena. Istirahat selama {pause} detik.</color>");

            float elapsedPause = 0f;
            while (elapsedPause < pause)
            {
                if (!IsPaused)
                    elapsedPause += Time.deltaTime;

                yield return null;
            }
        }
    }

    public void PausePatrol()
    {
        pauseRequestCount++;
        IsMoving = false;
        if (bossVisual != null) bossVisual.SetThrusterActive(false);
        StopMovementSfx();
    }

    public void ResumePatrol()
    {
        pauseRequestCount = Mathf.Max(0, pauseRequestCount - 1);
    }

    public void StopPatrol()
    {
        isPatrolling = false;
        pauseRequestCount = 0;
        StopMovementSfx();
        if (patrolCoroutine != null) StopCoroutine(patrolCoroutine);
    }

    public IEnumerator MoveToCenterRoutine()
    {
        PausePatrol();
        Vector3 centerPosition = new Vector3(0f, logicalPosition.y, logicalPosition.z);
        StopMovementSfx();

        if (centerPosition.x > logicalPosition.x)
            transform.localScale = new Vector3(-1f, 1f, 1f);
        else if (centerPosition.x < logicalPosition.x)
            transform.localScale = new Vector3(1f, 1f, 1f);

        if (bossVisual != null) bossVisual.SetThrusterActive(true);
        float moveSpeed = patrolSpeed * 1.5f;

        BossHealth health = GetComponent<BossHealth>();

        shakeTimer = 0f; // Reset timer

        while (Vector3.Distance(logicalPosition, centerPosition) > 0.05f)
        {
            if (health != null && health.IsDead)
            {
                IsMoving = false; // <-- TAMBAHAN BARU
                yield break;
            }

            // --- TAMBAHAN BARU ---
            IsMoving = true;

            HandleMovementCameraShake();
            HandleMovementSfx();

            logicalPosition = Vector3.MoveTowards(
                logicalPosition, centerPosition,
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }

        // --- TAMBAHAN BARU ---
        IsMoving = false;
        StopMovementSfx();

        logicalPosition = centerPosition;
        if (bossVisual != null) bossVisual.SetThrusterActive(false);
    }

    // --- FUNGSI BARU UNTUK MENGHITUNG GETARAN BERDASARKAN JARAK ---
    private void HandleMovementCameraShake()
    {
        if (playerTransform == null) return;

        shakeTimer -= Time.deltaTime;
        if (shakeTimer <= 0f)
        {
            // 1. Hitung jarak antara Bos dan Player
            float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

            // 2. Jika Player berada dalam jangkauan getaran
            if (distanceToPlayer <= maxShakeDistance)
            {
                // 3. Semakin dekat jaraknya, semakin mendekati angka 1. Semakin jauh, mendekati angka 0.
                float intensityMultiplier = 1f - (distanceToPlayer / maxShakeDistance);

                // 4. Kalikan angka tersebut dengan getaran maksimal
                float currentShakeIntensity = maxShakeIntensity * intensityMultiplier;

                // 5. Eksekusi getaran
                CameraShake.Instance?.Shake(shakeDuration, currentShakeIntensity);
            }

            // Reset timer untuk getaran berikutnya
            shakeTimer = shakeInterval;
        }
    }

    private void HandleMovementSfx()
    {
        if (movementSfx == null || SoundManager.Instance == null)
            return;

        if (isMovementSfxPlaying)
            return;

        if (!useDistanceBasedSfx)
            SoundManager.Instance.PlayLoopingSFX(movementSfx);
        else
            SoundManager.Instance.PlayLoopingSFX(
                movementSfx,
                transform,
                movementSfxMinDistance,
                movementSfxMaxDistance);
        
        isMovementSfxPlaying = true;
    }

    private void StopMovementSfx()
    {
        if (!isMovementSfxPlaying)
            return;

        SoundManager.Instance?.StopLoopingSFX(0.05f);
        isMovementSfxPlaying = false;
    }

    // --- FUNGSI BARU UNTUK MENGECEK ARAH HADAP ---
    public bool IsFacingRight()
    {
        // Karena di kodemu skala X menjadi -1 saat bergerak ke kanan
        return transform.localScale.x < 0f;
    }
}
