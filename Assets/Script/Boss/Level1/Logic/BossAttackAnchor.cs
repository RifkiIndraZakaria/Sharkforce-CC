using UnityEngine;
using System.Collections;

public class BossAttackAnchor : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] private GameObject warningLinePrefab;  // garis peringatan
    [SerializeField] private GameObject anchorPrefab;       // jangkar yang jatuh
    [SerializeField] private GameObject anchorChainPrefab;  // rantai
    [SerializeField] private float warningDuration = 1.5f;
    [SerializeField] private float dropSpeed = 15f;
    [SerializeField] private Transform dropPoint;          // titik jatuh

    [Header("Chain — titik lemah")]
    [SerializeField] private float chainDashDamage = 50f; // damage saat rantai di-dash

    private BossHealth bossHealth;
    private BossVisual bossVisual;
    private GameObject activeChain;
    private bool chainActive = false;

    private void Awake()
    {
        bossHealth = GetComponentInParent<BossHealth>();
        bossVisual = GetComponentInParent<BossVisual>();
    }

    public IEnumerator ExecuteAttack()
    {
        // 1. Tentukan posisi drop acak
        float targetX = Random.Range(-4f, 4f);
        Vector3 dropPos = new Vector3(targetX,
                          dropPoint.position.y, 0f);

        // 2. Tampilkan warning line
        GameObject warning = null;
        if (warningLinePrefab != null)
        {
            warning = Instantiate(warningLinePrefab, dropPos,
                      Quaternion.identity);
        }

        yield return new WaitForSeconds(warningDuration);

        // Hapus warning
        if (warning != null) Destroy(warning);

        // 3. Spawn jangkar dan jatuhkan
        if (anchorPrefab != null)
        {
            GameObject anchor = Instantiate(anchorPrefab,
                new Vector3(targetX, dropPoint.position.y, 0f),
                Quaternion.identity);

            Rigidbody2D anchorRb = anchor.GetComponent<Rigidbody2D>();
            if (anchorRb != null)
                anchorRb.linearVelocity = Vector2.down * dropSpeed;

            // 4. Screen shake saat mendarat
            yield return new WaitForSeconds(0.5f);
            CameraShake.Instance?.Shake(0.4f, 0.3f);

            // 5. Spawn rantai sebagai titik lemah
            if (anchorChainPrefab != null)
            {
                activeChain = Instantiate(anchorChainPrefab,
                               anchor.transform.position,
                               Quaternion.identity);
                chainActive = true;

                // Tunggu player dash ke rantai atau timeout
                float timeout = 5f;
                float elapsed = 0f;

                while (chainActive && elapsed < timeout)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                // Bersihkan
                if (activeChain != null) Destroy(activeChain);
            }

            Destroy(anchor);
        }
    }

    // Dipanggil saat player dash ke rantai
    public void OnChainDashed()
    {
        if (!chainActive) return;
        chainActive = false;
        bossHealth.TakeDamage(chainDashDamage);
        bossVisual.DestroyCrane();
        CameraShake.Instance?.Shake(0.5f, 0.4f);
    }
}