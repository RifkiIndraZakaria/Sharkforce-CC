using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAttackAnchor : MonoBehaviour
{
    // ──────────────────────────────────────────
    // Inspector
    // ──────────────────────────────────────────

    [Header("Setting")]
    [SerializeField] private GameObject warningLinePrefab;
    [SerializeField] private GameObject anchorPrefab;
    [SerializeField] private GameObject anchorChainPrefab;
    [SerializeField] private GameObject anchorImpactParticlePrefab;
    [SerializeField] private float warningDuration = 1.5f;
    [SerializeField] private float dropSpeed = 8f;
    [SerializeField] private float riseSpeed = 4f;
    [SerializeField] private float stopDepth = -8f;
    [SerializeField] private Transform dropPoint;

    [Header("Chain")]
    [SerializeField] private float chainDashDamage = 50f;
    [SerializeField] private float chainActiveTime = 4f;

    [Header("Chain Damage Setting")]
    [SerializeField] private float dashCooldown = 0.5f;

    [Header("Chain Flash Effect")]
    [SerializeField] private Color chainFlashColor = Color.red;
    [SerializeField] private float chainFlashDuration = 0.1f;
    [SerializeField] private GameObject chainDashHintPrefab;

    [Header("Audio")]
    [Tooltip("Suara berulang saat jangkar turun/naik (misal: bunyi gir/rantai)")]
    [SerializeField] private AudioClip chainMovingSound;
    [Tooltip("Jeda waktu antar putaran suara rantai (detik)")]
    [SerializeField] private float chainMovingSoundInterval = 0.2f;

    [Space(10)]
    [Tooltip("Suara keras saat jangkar menghantam dasar laut")]
    [SerializeField] private AudioClip anchorImpactSound;
    [Tooltip("Suara saat player BERHASIL mengenai rantai")]
    [SerializeField] private AudioClip chainHitSuccessSound;
    [Tooltip("Suara saat rantai PUTUS setelah hit ke-3")]
    [SerializeField] private AudioClip chainBrokenSound;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 20f;
    [SerializeField] private float chainLoopMinDistance = 2f;
    [SerializeField] private float chainLoopMaxDistance = 10f;

    // ──────────────────────────────────────────
    // Targeting
    // ──────────────────────────────────────────

    [Header("Targeting")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float predictTime = 0.5f;
    [SerializeField] private float targetRandomOffset = 0.8f;
    [SerializeField] private float arenaMinX = -6f;
    [SerializeField] private float arenaMaxX = 6f;

    // ──────────────────────────────────────────
    // Private state
    // ──────────────────────────────────────────

    private int currentChainHits = 0;
    private int maxHitsPerAttack = 3;
    private float lastDashTime = 0f;
    private bool chainActive = false;

    private BossHealth bossHealth;
    private BossVisual bossVisual;
    private BossMovement bossMovement;
    private Rigidbody2D playerRb;

    private List<GameObject> activeChainLinks = new List<GameObject>();
    private float chainSpriteHeight = 0f;

    private enum TargetStrategy { Direct, Predict, Flank }
    private TargetStrategy nextStrategy = TargetStrategy.Direct;

    // ──────────────────────────────────────────
    // Unity Lifecycle
    // ──────────────────────────────────────────

    private void Awake()
    {
        bossHealth = GetComponentInParent<BossHealth>();
        bossVisual = GetComponentInParent<BossVisual>();
        bossMovement = GetComponentInParent<BossMovement>();

        if (anchorChainPrefab != null)
        {
            SpriteRenderer sr = anchorChainPrefab.GetComponent<SpriteRenderer>();
            chainSpriteHeight = sr != null ? sr.bounds.size.y : 0.5f;
        }
    }

    public void SetPlayer(Transform player)
    {
        playerTransform = player;
        if (player != null)
            playerRb = player.GetComponent<Rigidbody2D>();
    }

    public IEnumerator ExecuteAttack()
    {
        if (bossMovement != null)
        {
            bossMovement.PausePatrol();
            bossMovement.IsMovementLocked = true; // KUNCI MUTLAK PERGERAKAN
        }

        float targetX = CalculateTargetX();
        Vector3 startPos = new Vector3(targetX, dropPoint.position.y, 0f);

        GameObject warning = null;
        if (warningLinePrefab != null)
            warning = Instantiate(warningLinePrefab, startPos, Quaternion.identity);

        yield return new WaitForSeconds(warningDuration);
        if (warning != null) Destroy(warning);

        if (anchorPrefab == null)
        {
            // Buka kunci jika gagal
            if (bossMovement != null) bossMovement.IsMovementLocked = false;
            yield break;
        }

        GameObject anchor = Instantiate(anchorPrefab, startPos, Quaternion.identity);
        Rigidbody2D anchorRb = anchor.GetComponent<Rigidbody2D>();
        if (anchorRb != null)
        {
            anchorRb.bodyType = RigidbodyType2D.Kinematic;
            anchorRb.gravityScale = 0f;
        }

        yield return StartCoroutine(MoveAnchor(anchor, startPos, new Vector3(targetX, stopDepth, 0f), dropSpeed));

        CameraShake.Instance?.Shake(0.4f, 10f);
        SpawnAnchorImpactEffect(anchor.transform.position);
        PlayConfiguredSfx(anchorImpactSound, anchor.transform.position);

        currentChainHits = 0;
        chainActive = true;

        GameObject hint = null;
        if (chainDashHintPrefab != null)
            hint = Instantiate(chainDashHintPrefab, anchor.transform.position + Vector3.up * 1.5f, Quaternion.identity);

        float elapsed = 0f;
        while (chainActive && elapsed < chainActiveTime)
        {
            elapsed += Time.deltaTime;
            DrawChain(dropPoint.position, anchor.transform.position);

            if (hint != null)
                hint.transform.position = anchor.transform.position + Vector3.up * 1.5f;

            yield return null;
        }

        chainActive = false;
        if (hint != null) Destroy(hint);

        // 3. Menarik jangkar kembali (Boss DIPASTIKAN TERKUNCI di sini)
        yield return StartCoroutine(RetractAnchor(anchor, dropPoint, riseSpeed));

        Destroy(anchor);
        ClearChainVisuals();

        // JANGKAR SUDAH BENAR-BENAR BERSIH, BARU BOSS BOLEH BERGERAK
        if (bossMovement != null)
        {
            bossMovement.IsMovementLocked = false; // BUKA KUNCI
            bossMovement.ResumePatrol();
        }
    }

    // ──────────────────────────────────────────
    // Targeting Logic 
    // ──────────────────────────────────────────

    private float CalculateTargetX()
    {
        float x;
        switch (nextStrategy)
        {
            case TargetStrategy.Direct:
                x = playerTransform != null ? playerTransform.position.x : Random.Range(arenaMinX, arenaMaxX);
                nextStrategy = TargetStrategy.Predict;
                break;
            case TargetStrategy.Predict:
                x = GetPredictedPlayerX();
                nextStrategy = TargetStrategy.Flank;
                break;
            case TargetStrategy.Flank:
                x = GetFlankX();
                nextStrategy = TargetStrategy.Direct;
                break;
            default:
                x = Random.Range(arenaMinX, arenaMaxX);
                break;
        }

        x += Random.Range(-targetRandomOffset, targetRandomOffset);
        return Mathf.Clamp(x, arenaMinX, arenaMaxX);
    }

    private float GetPredictedPlayerX()
    {
        if (playerTransform == null) return Random.Range(arenaMinX, arenaMaxX);
        float currentX = playerTransform.position.x;
        if (playerRb != null) return currentX + playerRb.linearVelocity.x * predictTime;
        return currentX;
    }

    private float GetFlankX()
    {
        if (playerTransform == null) return Random.Range(arenaMinX, arenaMaxX);
        float arenaCenter = (arenaMinX + arenaMaxX) / 2f;
        float playerX = playerTransform.position.x;
        bool playerIsLeft = playerX < arenaCenter;

        if (playerIsLeft) return Random.Range(arenaCenter + 0.5f, arenaMaxX);
        else return Random.Range(arenaMinX, arenaCenter - 0.5f);
    }

    // ──────────────────────────────────────────
    // Chain / Rantai - Hit Logic
    // ──────────────────────────────────────────

    public bool OnChainDashed(Vector2 hitPosition, float incomingDashDamage)
    {
        if (!chainActive) return false;
        if (Time.time - lastDashTime < dashCooldown) return false;
        if (currentChainHits >= maxHitsPerAttack) return false;

        lastDashTime = Time.time;
        currentChainHits++;
        float appliedDamage = incomingDashDamage * chainDashDamage;
        bossHealth.TakeDamage(appliedDamage);

        if (currentChainHits >= maxHitsPerAttack)
        {
            // Rantai Putus!
            chainActive = false;
            bossVisual?.DestroyCrane();
            CameraShake.Instance?.Shake(0.6f, 0.4f);

            // --- MAIN SUARA RANTAI PUTUS ---
            PlayConfiguredSfx(chainBrokenSound, hitPosition);

            return true;
        }
        else
        {
            // Rantai Retak (Hit Sukses)
            CameraShake.Instance?.Shake(0.3f, 0.2f);

            // --- MAIN SUARA HIT SUKSES ---
            PlayConfiguredSfx(chainHitSuccessSound, hitPosition);

            GameObject closestLink = GetClosestChainLink(hitPosition);
            if (closestLink != null)
                StartCoroutine(FlashSingleChainRoutine(closestLink));

            return true;
        }
    }

    // ──────────────────────────────────────────
    // Movement helpers
    // ──────────────────────────────────────────

    private IEnumerator MoveAnchor(GameObject anchor, Vector3 from, Vector3 to, float speed)
    {
        float distance = Vector3.Distance(from, to);
        float duration = distance / speed;
        float elapsed = 0f;

        // Timer khusus untuk memutar suara rantai berulang-ulang
        float nextSoundTime = 0f;

        while (elapsed < duration && anchor != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            anchor.transform.position = Vector3.Lerp(from, to, t);
            DrawChain(dropPoint.position, anchor.transform.position);

            // --- LOGIKA SUARA RANTAI ---
            if (elapsed >= nextSoundTime && chainMovingSound != null)
            {
                PlayConfiguredSfx(chainMovingSound, anchor.transform.position, chainLoopMinDistance, chainLoopMaxDistance);
                nextSoundTime += chainMovingSoundInterval;
            }

            yield return null;
        }

        if (anchor != null) anchor.transform.position = to;
    }

    private IEnumerator RetractAnchor(GameObject anchor, Transform target, float speed)
    {
        const float anchorRotationOffset = -90f;
        float nextSoundTime = 0f;
        float elapsed = 0f;

        while (anchor != null && target != null)
        {
            elapsed += Time.deltaTime;
            Vector3 targetPos = target.position;
            Vector3 direction = (targetPos - anchor.transform.position).normalized;

            if (direction != Vector3.zero)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                anchor.transform.rotation = Quaternion.Euler(0f, 0f, angle + anchorRotationOffset);
            }

            anchor.transform.position = Vector3.MoveTowards(
                anchor.transform.position, targetPos, speed * Time.deltaTime);

            DrawChain(target.position, anchor.transform.position);

            // --- LOGIKA SUARA RANTAI SAAT DITARIK NAIK ---
            if (elapsed >= nextSoundTime && chainMovingSound != null)
            {
                PlayConfiguredSfx(chainMovingSound, anchor.transform.position, chainLoopMinDistance, chainLoopMaxDistance);
                nextSoundTime += chainMovingSoundInterval;
            }

            if (Vector3.Distance(anchor.transform.position, targetPos) < 0.1f)
                break;

            yield return null;
        }
    }

    private void DrawChain(Vector3 startPoint, Vector3 endPoint)
    {
        if (chainSpriteHeight <= 0 || anchorChainPrefab == null) return;

        activeChainLinks.RemoveAll(item => item == null);

        float distance = Vector3.Distance(startPoint, endPoint);
        Vector3 direction = (endPoint - startPoint).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        const float spriteRotationOffset = -90f;

        int requiredLinks = Mathf.CeilToInt(distance / chainSpriteHeight);

        while (activeChainLinks.Count < requiredLinks)
            activeChainLinks.Add(Instantiate(anchorChainPrefab));

        for (int i = 0; i < activeChainLinks.Count; i++)
        {
            if (activeChainLinks[i] == null) continue;

            if (i < requiredLinks)
            {
                activeChainLinks[i].SetActive(true);
                float offsetDistance = (i * chainSpriteHeight) + (chainSpriteHeight / 2f);
                if (offsetDistance > distance) offsetDistance = distance;

                activeChainLinks[i].transform.position = startPoint + direction * offsetDistance;
                activeChainLinks[i].transform.rotation = Quaternion.Euler(0f, 0f, angle + spriteRotationOffset);
            }
            else
            {
                activeChainLinks[i].SetActive(false);
            }
        }
    }

    private void ClearChainVisuals()
    {
        foreach (var link in activeChainLinks)
            if (link != null) Destroy(link);
        activeChainLinks.Clear();
    }

    private GameObject GetClosestChainLink(Vector2 pos)
    {
        GameObject closest = null;
        float minDist = float.MaxValue;

        foreach (var link in activeChainLinks)
        {
            if (link == null || !link.activeSelf) continue;
            float dist = Vector2.Distance(pos, (Vector2)link.transform.position);
            if (dist < minDist) { minDist = dist; closest = link; }
        }

        return closest;
    }

    private IEnumerator FlashSingleChainRoutine(GameObject link)
    {
        SpriteRenderer sr = link.GetComponent<SpriteRenderer>();
        if (sr == null) yield break;

        sr.color = chainFlashColor;
        yield return new WaitForSeconds(chainFlashDuration);
        if (sr != null) sr.color = Color.white;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(arenaMinX, 0f, 0f), new Vector3(arenaMaxX, 0f, 0f));
    }

    private void SpawnAnchorImpactEffect(Vector3 position)
    {
        if (anchorImpactParticlePrefab == null)
            return;

        Instantiate(anchorImpactParticlePrefab, position, Quaternion.identity);
    }

    private void PlayConfiguredSfx(
        AudioClip clip,
        Vector3? worldPosition = null,
        float? minDistanceOverride = null,
        float? maxDistanceOverride = null)
    {
        if (clip == null || SoundManager.Instance == null)
            return;

        if (!useDistanceBasedSfx)
        {
            SoundManager.Instance.PlaySFX(clip);
            return;
        }

        SoundManager.Instance.PlayWorldSFX(
            clip,
            worldPosition ?? transform.position,
            1f,
            minDistanceOverride ?? sfxMinDistance,
            maxDistanceOverride ?? sfxMaxDistance);
    }
}
