using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAttackAnchor : MonoBehaviour
{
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

    [Header("Chain Interrupt Settings")]
    [SerializeField] private int maxHitsPerAttack = 3;
    [SerializeField] private AudioClip chainHitSuccessSound; // Suara saat damage masuk
    [SerializeField] private AudioClip chainBrokenSound;     // Suara saat rantai putus
    private int currentChainHits = 0;


    private float lastDashTime = 0f;
    private BossHealth bossHealth;
    private BossVisual bossVisual;
    private bool chainActive = false;
    private BossMovement bossMovement;

    private List<GameObject> activeChainLinks = new List<GameObject>();
    private float chainSpriteHeight = 0f;

    private void Awake()
    {
        bossHealth = GetComponentInParent<BossHealth>();
        bossVisual = GetComponentInParent<BossVisual>();
        bossMovement = GetComponentInParent<BossMovement>();

        if (anchorChainPrefab != null)
        {
            SpriteRenderer sr = anchorChainPrefab.GetComponent<SpriteRenderer>();
            if (sr != null)
                chainSpriteHeight = sr.bounds.size.y;
            else
                chainSpriteHeight = 0.5f;
        }
    }

    public IEnumerator ExecuteAttack()
    {
        if (bossMovement != null) bossMovement.PausePatrol();

        float targetX = Random.Range(-4f, 4f);
        Vector3 startPos = new Vector3(targetX, dropPoint.position.y, 0f);

        GameObject warning = null;
        if (warningLinePrefab != null)
            warning = Instantiate(warningLinePrefab, startPos, Quaternion.identity);

        yield return new WaitForSeconds(warningDuration);
        if (warning != null) Destroy(warning);

        if (anchorPrefab == null) yield break;

        GameObject anchor = Instantiate(anchorPrefab, startPos, Quaternion.identity);
        Rigidbody2D anchorRb = anchor.GetComponent<Rigidbody2D>();
        if (anchorRb != null)
        {
            anchorRb.bodyType = RigidbodyType2D.Kinematic;
            anchorRb.gravityScale = 0f;
        }

        yield return StartCoroutine(MoveAnchor(anchor, startPos, new Vector3(targetX, stopDepth, 0f), dropSpeed));

        CameraShake.Instance?.Shake(0.4f, 10f);
        SoundManager.Instance?.PlaySFX(null);

        // Reset hitungan setiap kali jangkar baru dijatuhkan
        currentChainHits = 0;
        chainActive = true;

        // Spawn hint di atas chain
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

            // Hint mengikuti posisi chain
            if (hint != null)
                hint.transform.position = anchor.transform.position
                                          + Vector3.up * 1.5f;

            yield return null;
        }

        chainActive = false;
        if (hint != null) Destroy(hint);

        yield return StartCoroutine(RetractAnchor(anchor, dropPoint, riseSpeed));

        Destroy(anchor);
        ClearChainVisuals();

        if (bossMovement != null) bossMovement.ResumePatrol();
    }

    private IEnumerator MoveAnchor(GameObject anchor, Vector3 from, Vector3 to, float moveSpeed)
    {
        float distance = Vector3.Distance(from, to);
        float duration = distance / moveSpeed;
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
        float spriteRotationOffset = -90f;

        int requiredLinks = Mathf.CeilToInt(distance / chainSpriteHeight);

        while (activeChainLinks.Count < requiredLinks)
        {
            GameObject newLink = Instantiate(anchorChainPrefab);
            activeChainLinks.Add(newLink);
        }

        for (int i = 0; i < activeChainLinks.Count; i++)
        {
            if (activeChainLinks[i] == null) continue;

            if (i < requiredLinks)
            {
                activeChainLinks[i].SetActive(true);
                float offsetDistance = (i * chainSpriteHeight) + (chainSpriteHeight / 2f);

                if (offsetDistance > distance) offsetDistance = distance;

                activeChainLinks[i].transform.position = startPoint + (direction * offsetDistance);
                activeChainLinks[i].transform.rotation = Quaternion.Euler(0f, 0f, angle + spriteRotationOffset);
            }
            else
            {
                activeChainLinks[i].SetActive(false);
            }
        }
    }

    private IEnumerator RetractAnchor(GameObject anchor, Transform targetTransform, float moveSpeed)
    {
        float anchorRotationOffset = -90f;

        while (anchor != null && targetTransform != null)
        {
            Vector3 targetPos = targetTransform.position;
            Vector3 direction = (targetPos - anchor.transform.position).normalized;

            if (direction != Vector3.zero)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                anchor.transform.rotation = Quaternion.Euler(0f, 0f, angle + anchorRotationOffset);
            }

            anchor.transform.position = Vector3.MoveTowards(anchor.transform.position, targetPos, moveSpeed * Time.deltaTime);

            DrawChain(targetTransform.position, anchor.transform.position);

            if (Vector3.Distance(anchor.transform.position, targetPos) < 0.1f)
            {
                break;
            }

            yield return null;
        }
    }

    private void ClearChainVisuals()
    {
        foreach (var link in activeChainLinks)
            if (link != null) Destroy(link);

        activeChainLinks.Clear();
    }

    // --- DIUBAH: Sekarang mengembalikan nilai bool ---
    public bool OnChainDashed(Vector2 hitPosition)
    {
        // Tolak hit jika rantai tidak aktif, sedang cooldown, atau sudah melewati batas hit
        if (!chainActive) return false;
        if (Time.time - lastDashTime < dashCooldown) return false;
        if (currentChainHits >= maxHitsPerAttack) return false;

        // Catat waktu dan tambah hitungan
        lastDashTime = Time.time;
        currentChainHits++;

        bossHealth.TakeDamage(chainDashDamage);

        // --- CEK APAKAH INI HIT TERAKHIR (INTERUPSI) ---
        if (currentChainHits >= maxHitsPerAttack)
        {
            // chainActive = false akan otomatis menghentikan loop di ExecuteAttack, 
            // sehingga jangkar akan langsung ditarik naik.
            chainActive = false;

            bossVisual?.DestroyCrane(); // Crane baru hancur di hit terakhir
            CameraShake.Instance?.Shake(0.6f, 0.4f);

            if (chainBrokenSound != null) SoundManager.Instance?.PlaySFX(chainBrokenSound);

            return true;
        }
        else
        {
            // Rantai kena hit tapi belum putus
            CameraShake.Instance?.Shake(0.3f, 0.2f);
            if (chainHitSuccessSound != null) SoundManager.Instance?.PlaySFX(chainHitSuccessSound);

            GameObject closestLink = GetClosestChainLink(hitPosition);
            if (closestLink != null)
            {
                StartCoroutine(FlashSingleChainRoutine(closestLink));
            }

            return true;
        }
    }

    // --- FUNGSI BARU: Mencari rantai terdekat ---
    private GameObject GetClosestChainLink(Vector2 pos)
    {
        GameObject closest = null;
        float minDist = float.MaxValue;

        foreach (var link in activeChainLinks)
        {
            if (link != null && link.activeSelf)
            {
                // Hitung jarak dari titik tabrakan ke setiap potongan rantai
                float dist = Vector2.Distance(pos, (Vector2)link.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = link;
                }
            }
        }
        return closest;
    }

    // --- DIUBAH: Coroutine ini sekarang hanya menerima SATU GameObject rantai ---
    private IEnumerator FlashSingleChainRoutine(GameObject link)
    {
        SpriteRenderer sr = link.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            // Ubah warna ke flash
            sr.color = chainFlashColor;

            // Tunggu selama durasi flash
            yield return new WaitForSeconds(chainFlashDuration);

            // Kembalikan warnanya ke putih (warna default) jika objek belum hancur
            if (sr != null)
            {
                sr.color = Color.white;
            }
        }
    }
}