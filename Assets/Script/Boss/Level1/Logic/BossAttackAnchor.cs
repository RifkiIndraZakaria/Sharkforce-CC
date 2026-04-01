using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAttackAnchor : MonoBehaviour
{
    // ──────────────────────────────────────────
    // Inspector — identik dengan BossAttackAnchor lama
    // ──────────────────────────────────────────

    [Header("Setting")]
    [SerializeField] private GameObject warningLinePrefab;
    [SerializeField] private GameObject anchorPrefab;
    [SerializeField] private GameObject anchorChainPrefab;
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
    [SerializeField] private AudioClip anchorImpactSound;
    [SerializeField] private AudioClip chainHitSuccessSound;
    [SerializeField] private AudioClip chainBrokenSound;

    [Header("Chain Interrupt Settings")]
    [SerializeField] private int maxHitsPerAttack = 3;

    // ──────────────────────────────────────────
    // Inspector — BARU (pengaturan targeting)
    // ──────────────────────────────────────────

    [Header("Targeting (BARU)")]
    [Tooltip("Drag Transform player di sini, atau isi lewat SetPlayer().")]
    [SerializeField] private Transform playerTransform;

    [Tooltip("Prediksi posisi player ke depan sebesar ini (detik).")]
    [SerializeField] private float predictTime = 0.5f;

    [Tooltip("Berapa unit dari posisi player jangkar bisa bergeser (agar tidak selalu tepat).")]
    [SerializeField] private float targetRandomOffset = 0.8f;

    [Tooltip("Batas kiri arena.")]
    [SerializeField] private float arenaMinX = -6f;

    [Tooltip("Batas kanan arena.")]
    [SerializeField] private float arenaMaxX = 6f;

    // ──────────────────────────────────────────
    // Private state
    // ──────────────────────────────────────────

    private int currentChainHits = 0;
    private float lastDashTime = 0f;
    private bool chainActive = false;

    private BossHealth bossHealth;
    private BossVisual bossVisual;
    private BossMovement bossMovement;
    private Rigidbody2D playerRb;

    private List<GameObject> activeChainLinks = new List<GameObject>();
    private float chainSpriteHeight = 0f;

    // Rotasi strategi serangan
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

    // ──────────────────────────────────────────
    // Public API
    // ──────────────────────────────────────────

    /// <summary>Dipanggil dari BossManager.Start() seperti sebelumnya.</summary>
    public void SetPlayer(Transform player)
    {
        playerTransform = player;
        if (player != null)
            playerRb = player.GetComponent<Rigidbody2D>();
    }

    public IEnumerator ExecuteAttack()
    {
        if (bossMovement != null) bossMovement.PausePatrol();

        // ── BARU: Tentukan targetX berdasarkan strategi ──
        float targetX = CalculateTargetX();

        Vector3 startPos = new Vector3(targetX, dropPoint.position.y, 0f);

        // Warning line
        GameObject warning = null;
        if (warningLinePrefab != null)
            warning = Instantiate(warningLinePrefab, startPos, Quaternion.identity);

        yield return new WaitForSeconds(warningDuration);
        if (warning != null) Destroy(warning);

        if (anchorPrefab == null) yield break;

        // Spawn jangkar
        GameObject anchor = Instantiate(anchorPrefab, startPos, Quaternion.identity);
        Rigidbody2D anchorRb = anchor.GetComponent<Rigidbody2D>();
        if (anchorRb != null)
        {
            anchorRb.bodyType = RigidbodyType2D.Kinematic;
            anchorRb.gravityScale = 0f;
        }

        yield return StartCoroutine(MoveAnchor(anchor, startPos,
                      new Vector3(targetX, stopDepth, 0f), dropSpeed));

        CameraShake.Instance?.Shake(0.4f, 10f);
        SoundManager.Instance?.PlaySFX(anchorImpactSound);

        currentChainHits = 0;
        chainActive = true;

        // Hint
        GameObject hint = null;
        if (chainDashHintPrefab != null)
            hint = Instantiate(chainDashHintPrefab,
                   anchor.transform.position + Vector3.up * 1.5f,
                   Quaternion.identity);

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

        yield return StartCoroutine(RetractAnchor(anchor, dropPoint, riseSpeed));

        Destroy(anchor);
        ClearChainVisuals();

        if (bossMovement != null) bossMovement.ResumePatrol();
    }

    // ──────────────────────────────────────────
    // Targeting Logic (BARU)
    // ──────────────────────────────────────────

    /// <summary>
    /// Pilih targetX berdasarkan strategi yang sedang aktif,
    /// lalu rotasi ke strategi berikutnya.
    /// </summary>
    private float CalculateTargetX()
    {
        float x;

        switch (nextStrategy)
        {
            // ── 1. DIRECT: Langsung di atas player ──
            case TargetStrategy.Direct:
                x = playerTransform != null
                    ? playerTransform.position.x
                    : Random.Range(arenaMinX, arenaMaxX);
                nextStrategy = TargetStrategy.Predict;
                break;

            // ── 2. PREDICT: Prediksi arah lari player ──
            case TargetStrategy.Predict:
                x = GetPredictedPlayerX();
                nextStrategy = TargetStrategy.Flank;
                break;

            // ── 3. FLANK: Jatuh di SISI LAIN dari posisi player ──
            //    Tujuan: memotong rute kabur player
            case TargetStrategy.Flank:
                x = GetFlankX();
                nextStrategy = TargetStrategy.Direct;
                break;

            default:
                x = Random.Range(arenaMinX, arenaMaxX);
                break;
        }

        // Tambahkan sedikit offset acak agar tidak terlalu presisi
        x += Random.Range(-targetRandomOffset, targetRandomOffset);

        // Clamp dalam batas arena
        return Mathf.Clamp(x, arenaMinX, arenaMaxX);
    }

    /// <summary>
    /// Prediksi posisi X player setelah predictTime detik
    /// berdasarkan velocity Rigidbody2D-nya.
    /// </summary>
    private float GetPredictedPlayerX()
    {
        if (playerTransform == null)
            return Random.Range(arenaMinX, arenaMaxX);

        float currentX = playerTransform.position.x;

        if (playerRb != null)
            return currentX + playerRb.linearVelocity.x * predictTime;

        return currentX;
    }

    /// <summary>
    /// Cari titik yang berlawanan dari sisi player terhadap tengah arena.
    /// Jika player di kiri → jatuhkan di kanan, dan sebaliknya.
    /// Ini memaksa player untuk melintas jangkar agar kabur.
    /// </summary>
    private float GetFlankX()
    {
        if (playerTransform == null)
            return Random.Range(arenaMinX, arenaMaxX);

        float arenaCenter = (arenaMinX + arenaMaxX) / 2f;
        float playerX = playerTransform.position.x;

        // Cari sisi yang berlawanan dengan posisi player
        bool playerIsLeft = playerX < arenaCenter;

        // Pilih acak di zona berlawanan
        if (playerIsLeft)
            return Random.Range(arenaCenter + 0.5f, arenaMaxX);
        else
            return Random.Range(arenaMinX, arenaCenter - 0.5f);
    }

    // ──────────────────────────────────────────
    // Chain / Rantai — identik dengan versi lama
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
            chainActive = false;
            bossVisual?.DestroyCrane();
            CameraShake.Instance?.Shake(0.6f, 0.4f);
            if (chainBrokenSound != null) SoundManager.Instance?.PlaySFX(chainBrokenSound);
            return true;
        }
        else
        {
            CameraShake.Instance?.Shake(0.3f, 0.2f);
            if (chainHitSuccessSound != null) SoundManager.Instance?.PlaySFX(chainHitSuccessSound);

            GameObject closestLink = GetClosestChainLink(hitPosition);
            if (closestLink != null)
                StartCoroutine(FlashSingleChainRoutine(closestLink));

            return true;
        }
    }

    // ──────────────────────────────────────────
    // Movement helpers — identik dengan versi lama
    // ──────────────────────────────────────────

    private IEnumerator MoveAnchor(GameObject anchor, Vector3 from, Vector3 to, float speed)
    {
        float distance = Vector3.Distance(from, to);
        float duration = distance / speed;
        float elapsed = 0f;

        while (elapsed < duration && anchor != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            anchor.transform.position = Vector3.Lerp(from, to, t);
            DrawChain(dropPoint.position, anchor.transform.position);
            yield return null;
        }

        if (anchor != null) anchor.transform.position = to;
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

                activeChainLinks[i].transform.position =
                    startPoint + direction * offsetDistance;
                activeChainLinks[i].transform.rotation =
                    Quaternion.Euler(0f, 0f, angle + spriteRotationOffset);
            }
            else
            {
                activeChainLinks[i].SetActive(false);
            }
        }
    }

    private IEnumerator RetractAnchor(GameObject anchor, Transform target, float speed)
    {
        const float anchorRotationOffset = -90f;

        while (anchor != null && target != null)
        {
            Vector3 targetPos = target.position;
            Vector3 direction = (targetPos - anchor.transform.position).normalized;

            if (direction != Vector3.zero)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                anchor.transform.rotation =
                    Quaternion.Euler(0f, 0f, angle + anchorRotationOffset);
            }

            anchor.transform.position = Vector3.MoveTowards(
                anchor.transform.position, targetPos, speed * Time.deltaTime);

            DrawChain(target.position, anchor.transform.position);

            if (Vector3.Distance(anchor.transform.position, targetPos) < 0.1f)
                break;

            yield return null;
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
        Gizmos.DrawLine(new Vector3(arenaMinX, 0f, 0f),
                        new Vector3(arenaMaxX, 0f, 0f));
    }
}
