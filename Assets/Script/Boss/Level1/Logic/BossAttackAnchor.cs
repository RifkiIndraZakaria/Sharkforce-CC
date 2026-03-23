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
    [SerializeField] private float dashCooldown = 0.5f; // Jeda antar dash

    private float lastDashTime = 0f;
    private BossHealth bossHealth;
    private BossVisual bossVisual;
    private bool chainActive = false;
    private BossMovement bossMovement;

    // --- VARIABEL BARU UNTUK OPTIMASI RANTAI ---
    private List<GameObject> activeChainLinks = new List<GameObject>();
    private float chainSpriteHeight = 0f;

    private void Awake()
    {
        bossHealth = GetComponentInParent<BossHealth>();
        bossVisual = GetComponentInParent<BossVisual>();
        bossMovement = GetComponentInParent<BossMovement>();

        // Mengambil ukuran presisi dari tinggi sprite rantai
        if (anchorChainPrefab != null)
        {
            SpriteRenderer sr = anchorChainPrefab.GetComponent<SpriteRenderer>();
            if (sr != null)
                chainSpriteHeight = sr.bounds.size.y;
            else
                chainSpriteHeight = 0.5f; // Angka cadangan jika tidak ada SpriteRenderer
        }
    }

    public IEnumerator ExecuteAttack()
    {
        if (bossMovement != null) bossMovement.PausePatrol();

        float targetX = Random.Range(-4f, 4f);
        Vector3 startPos = new Vector3(targetX, dropPoint.position.y, 0f);

        // 1. Warning line
        GameObject warning = null;
        if (warningLinePrefab != null)
            warning = Instantiate(warningLinePrefab, startPos, Quaternion.identity);

        yield return new WaitForSeconds(warningDuration);
        if (warning != null) Destroy(warning);

        if (anchorPrefab == null) yield break;

        // 2. Spawn anchor
        GameObject anchor = Instantiate(anchorPrefab, startPos, Quaternion.identity);
        Rigidbody2D anchorRb = anchor.GetComponent<Rigidbody2D>();
        if (anchorRb != null)
        {
            anchorRb.bodyType = RigidbodyType2D.Kinematic;
            anchorRb.gravityScale = 0f;
        }

        // 3. Animasi Turun (Sambil menggambar rantai)
        yield return StartCoroutine(MoveAnchor(anchor, startPos, new Vector3(targetX, stopDepth, 0f), dropSpeed));

        // 4. Mendarat (Rantai tetap digambar dari dropPoint ke anchor yang diam)
        CameraShake.Instance?.Shake(0.4f, 10f);
        SoundManager.Instance?.PlaySFX(null);

        // Rantai bisa diserang
        chainActive = true;
        float elapsed = 0f;

        while (chainActive && elapsed < chainActiveTime)
        {
            elapsed += Time.deltaTime;
            // Terus gambar rantai selama fase ini (kalau-kalau kapal bos bergerak)
            DrawChain(dropPoint.position, anchor.transform.position);
            yield return null;
        }
        chainActive = false;

        // 5. Animasi Naik
        yield return StartCoroutine(RetractAnchor(anchor, dropPoint, riseSpeed));

        // 6. Bersihkan Anchor & Rantai Visual
        Destroy(anchor);
        ClearChainVisuals();

        if (bossMovement != null) bossMovement.ResumePatrol();
    }

    // Gerak anchor yang sudah dibersihkan dari logika Instantiate rantai
    private IEnumerator MoveAnchor(GameObject anchor, Vector3 from, Vector3 to, float moveSpeed)
    {
        float distance = Vector3.Distance(from, to);
        float duration = distance / moveSpeed;
        float elapsed = 0f;

        while (elapsed < duration && anchor != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            anchor.transform.position = Vector3.Lerp(from, to, t); // Saya hapus t*t agar kecepatannya linear, tambahkan lagi jika ingin efek ease-in

            // Panggil fungsi menggambar rantai setiap frame jangkar bergerak
            DrawChain(dropPoint.position, anchor.transform.position);
            yield return null;
        }

        if (anchor != null) anchor.transform.position = to;
    }

    // --- FUNGSI MENGGAMBAR RANTAI (YANG SUDAH DIPERBAIKI DENGAN ROTASI) ---
    private void DrawChain(Vector3 startPoint, Vector3 endPoint)
    {
        if (chainSpriteHeight <= 0 || anchorChainPrefab == null) return;

        // PENTING: Bersihkan list dari objek yang sudah hancur/null
        activeChainLinks.RemoveAll(item => item == null);

        float distance = Vector3.Distance(startPoint, endPoint);
        Vector3 direction = (endPoint - startPoint).normalized;

        // --- TAMBAHAN BARU: Hitung sudut rotasi berdasarkan arah ---
        // Atan2 menghasilkan sudut dalam radian, kita ubah ke derajat (Rad2Deg).
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // OFFSET ROTASI:
        // Jika gambar (sprite) asli rantaimu menghadap ke BAWAH, ubah nilai ini jadi +90f
        // Jika gambar asli rantaimu menghadap ke ATAS, ubah nilai ini jadi -90f
        // Jika gambar asli rantaimu menghadap ke KANAN, biarkan 0f
        float spriteRotationOffset = -90f; // Sesuaikan dengan gambarmu!

        int requiredLinks = Mathf.CeilToInt(distance / chainSpriteHeight);

        // Jika rantai kurang, buat baru
        while (activeChainLinks.Count < requiredLinks)
        {
            GameObject newLink = Instantiate(anchorChainPrefab);
            activeChainLinks.Add(newLink);
        }

        // Atur posisi dan rotasi setiap rantai yang aktif
        for (int i = 0; i < activeChainLinks.Count; i++)
        {
            if (activeChainLinks[i] == null) continue;

            if (i < requiredLinks)
            {
                activeChainLinks[i].SetActive(true);
                float offsetDistance = (i * chainSpriteHeight) + (chainSpriteHeight / 2f);

                if (offsetDistance > distance) offsetDistance = distance;

                // 1. Set Posisi
                activeChainLinks[i].transform.position = startPoint + (direction * offsetDistance);

                // 2. Set Rotasi (TAMBAHAN BARU)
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
        // OFFSET ROTASI JANGKAR:
        // Karena gambar jangkar biasanya menghadap ke BAWAH, 
        // kamu mungkin perlu menyesuaikan angka ini (biasanya 90f atau -90f)
        float anchorRotationOffset = -90f;

        while (anchor != null && targetTransform != null)
        {
            Vector3 targetPos = targetTransform.position;

            // 1. Hitung arah dari jangkar menuju ke dropPoint
            Vector3 direction = (targetPos - anchor.transform.position).normalized;

            // 2. Terapkan kemiringan pada jangkar
            if (direction != Vector3.zero)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                anchor.transform.rotation = Quaternion.Euler(0f, 0f, angle + anchorRotationOffset);
            }

            // 3. Gerakkan jangkar secara bertahap menuju dropPoint
            anchor.transform.position = Vector3.MoveTowards(anchor.transform.position, targetPos, moveSpeed * Time.deltaTime);

            // 4. Terus update gambar rantai selama ditarik pulang
            DrawChain(targetTransform.position, anchor.transform.position);

            // Jika jaraknya sudah sangat dekat, hentikan tarikan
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
        {
            // Keamanan tambahan: cek null sebelum menonaktifkan
            if (link != null)
            {
                link.SetActive(false);
            }
        }
    }

    public void OnChainDashed()
    {
        // Jika rantai sedang tidak aktif (jangkar sedang naik/turun), abaikan
        if (!chainActive) return;

        // Cek apakah sudah melewati waktu jeda (cooldown) sejak dash terakhir
        if (Time.time - lastDashTime < dashCooldown) return;

        // Catat waktu dash saat ini
        lastDashTime = Time.time;

        // Kurangi darah bos
        bossHealth.TakeDamage(chainDashDamage);

        // (Opsional) Efek visual
        bossVisual?.DestroyCrane();
        CameraShake.Instance?.Shake(0.5f, 0.4f);

        // KUNCI: Kita MENGHAPUS "chainActive = false;" di sini.
        // Sehingga jangkar akan tetap di bawah sampai waktu "chainActiveTime" habis.
    }
}