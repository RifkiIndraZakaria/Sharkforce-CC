using UnityEngine;
using System.Collections;

public class BossMovement : MonoBehaviour
{
    public bool IsMoving { get; private set; }

    // --- TAMBAHAN BARU: Pengunci pergerakan mutlak ---
    public bool IsMovementLocked { get; set; } = false;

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

    [Header("Proximity Camera Shake")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float maxShakeDistance = 15f;
    [SerializeField] private float maxShakeIntensity = 0.5f;
    [SerializeField] private float shakeDuration = 0.15f;
    [SerializeField] private float shakeInterval = 0.2f;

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

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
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
            // Tambahan pengecekan IsMovementLocked
            while (IsPaused || IsMovementLocked)
            {
                if (bossVisual != null) bossVisual.SetThrusterActive(false);
                IsMoving = false;
                StopMovementSfx();
                yield return null;
            }

            float targetX = movingToRight ? patrolMaxX : patrolMinX;

            while (Mathf.Abs(logicalPosition.x - targetX) > 0.05f)
            {
                // Tambahan pengecekan IsMovementLocked di dalam loop jalan
                if (!IsPaused && !IsMovementLocked)
                {
                    IsMoving = true;

                    if (targetX > logicalPosition.x)
                        transform.localScale = new Vector3(-1f, 1f, 1f);
                    else
                        transform.localScale = new Vector3(1f, 1f, 1f);

                    if (bossVisual != null) bossVisual.SetThrusterActive(true);

                    HandleMovementCameraShake();
                    HandleMovementSfx();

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

            IsMoving = false;
            StopMovementSfx();
            logicalPosition.x = targetX;

            if (bossVisual != null) bossVisual.SetThrusterActive(false);

            movingToRight = !movingToRight;
            if (movingToRight)
                transform.localScale = new Vector3(-1f, 1f, 1f);
            else
                transform.localScale = new Vector3(1f, 1f, 1f);

            float pause = Random.Range(patrolPauseMin, patrolPauseMax);
            float elapsedPause = 0f;

            while (elapsedPause < pause)
            {
                if (!IsPaused && !IsMovementLocked)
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
        shakeTimer = 0f;

        while (Vector3.Distance(logicalPosition, centerPosition) > 0.05f)
        {
            if (health != null && health.IsDead)
            {
                IsMoving = false;
                yield break;
            }

            IsMoving = true;
            HandleMovementCameraShake();
            HandleMovementSfx();

            logicalPosition = Vector3.MoveTowards(
                logicalPosition, centerPosition,
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }

        IsMoving = false;
        StopMovementSfx();

        logicalPosition = centerPosition;
        if (bossVisual != null) bossVisual.SetThrusterActive(false);
    }

    private void HandleMovementCameraShake()
    {
        if (playerTransform == null) return;

        shakeTimer -= Time.deltaTime;
        if (shakeTimer <= 0f)
        {
            float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            if (distanceToPlayer <= maxShakeDistance)
            {
                float intensityMultiplier = 1f - (distanceToPlayer / maxShakeDistance);
                float currentShakeIntensity = maxShakeIntensity * intensityMultiplier;
                CameraShake.Instance?.Shake(shakeDuration, currentShakeIntensity);
            }
            shakeTimer = shakeInterval;
        }
    }

    private void HandleMovementSfx()
    {
        if (movementSfx == null || SoundManager.Instance == null) return;
        if (isMovementSfxPlaying) return;

        if (!useDistanceBasedSfx)
            SoundManager.Instance.PlayLoopingSFX(movementSfx);
        else
            SoundManager.Instance.PlayLoopingSFX(movementSfx, transform, movementSfxMinDistance, movementSfxMaxDistance);

        isMovementSfxPlaying = true;
    }

    private void StopMovementSfx()
    {
        if (!isMovementSfxPlaying) return;
        SoundManager.Instance?.StopLoopingSFX(0.05f);
        isMovementSfxPlaying = false;
    }

    public bool IsFacingRight()
    {
        return transform.localScale.x < 0f;
    }
}