using UnityEngine;
using System.Collections;

public class BossBomb : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private SpriteRenderer bombSprite;
    [SerializeField] private GameObject explosionRadiusPrefab;
    [SerializeField] private GameObject explosionEffectPrefab;

    [Header("Setting")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private float explosionRadius = 3f;
    [SerializeField] private float fallSpeed = 8f;
    [SerializeField] private float warningDuration = 1.2f;

    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 8f;
    [SerializeField] private float knockbackDuration = 0.4f;
    [SerializeField] private float upwardKnockbackBias = 0.5f;

    // --- TAMBAHAN BARU: Pengaturan Rotasi ---
    [Header("Rotation Setting")]
    [SerializeField] private float rotationSpeed = 150f; // Seberapa cepat bom berputar saat jatuh

    [Header("Audio")]
    [SerializeField] private AudioClip sfxExplode;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 18f;

    private Vector3 targetPosition;
    private bool hasExploded = false;

    public void Initialize(Vector3 target)
    {
        targetPosition = target;
        StartCoroutine(BombSequence());
    }

    private IEnumerator BombSequence()
    {
        // 1. Matikan sementara gambar bom
        if (bombSprite != null) bombSprite.enabled = false;

        GameObject warningCircle = null;
        if (explosionRadiusPrefab != null)
        {
            warningCircle = Instantiate(explosionRadiusPrefab,
                            new Vector3(targetPosition.x, targetPosition.y, 0f),
                            Quaternion.identity);

            warningCircle.transform.localScale = Vector3.one * explosionRadius * 2f;

            StartCoroutine(AnimateWarningCircle(warningCircle, warningDuration));
        }

        // 2. Tunggu warning selesai
        yield return new WaitForSeconds(warningDuration);

        // 3. Munculkan bom dan mulai jatuhkan
        if (bombSprite != null) bombSprite.enabled = true;

        Vector3 startPos = new Vector3(targetPosition.x, targetPosition.y + 10f, 0f);
        transform.position = startPos;

        // --- TAMBAHAN BARU: Atur kemiringan dan arah putaran awal ---
        // Miringkan bom sedikit secara acak di awal (antara -30 sampai 30 derajat)
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f));

        // Tentukan apakah bom akan berputar ke kiri atau ke kanan secara acak
        float currentRotationSpeed = rotationSpeed * (Random.value > 0.5f ? 1f : -1f);

        float elapsed = 0f;
        float duration = 10f / fallSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t;

            // Gerakkan bom ke bawah
            transform.position = Vector3.Lerp(startPos, targetPosition, eased);

            // --- TAMBAHAN BARU: Putar bom secara terus-menerus selama jatuh ---
            transform.Rotate(0f, 0f, currentRotationSpeed * Time.deltaTime);

            yield return null;
        }

        transform.position = targetPosition;

        // (Opsional) Kembalikan posisinya jadi tegak lurus tepat saat menyentuh tanah/meledak
        transform.rotation = Quaternion.identity;

        // 4. Ledakan
        Explode(warningCircle);
    }

    private IEnumerator AnimateWarningCircle(GameObject circle, float duration)
    {
        if (circle == null) yield break;

        SpriteRenderer sr = circle.GetComponentInChildren<SpriteRenderer>();
        if (sr == null) yield break;

        float elapsed = 0f;
        float nextBlink = 0f;
        bool visible = true;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            if (elapsed >= nextBlink)
            {
                visible = !visible;
                sr.enabled = visible;

                float currentBlinkRate = Mathf.Lerp(0.2f, 0.04f, elapsed / duration);
                nextBlink = elapsed + currentBlinkRate;
            }

            float t = elapsed / duration;
            sr.color = Color.Lerp(
                new Color(1f, 0.5f, 0.5f, 0.3f),
                new Color(1f, 0f, 0f, 0.6f), t);

            yield return null;
        }

        if (circle != null)
            sr.enabled = true;
    }

    private void Explode(GameObject warningCircle)
    {
        if (hasExploded) return;
        hasExploded = true;

        if (warningCircle != null) Destroy(warningCircle);

        PlayConfiguredSfx(sfxExplode);
        CameraShake.Instance?.Shake(0.4f, 1f);

        if (explosionEffectPrefab != null)
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);

        foreach (var hit in hits)
        {
            SeaweedWave rumput = hit.GetComponent<SeaweedWave>();
            if (rumput != null)
            {
                // Jika rumput di sebelah kanan bom, dorong ke kanan (positif 10)
                // Jika di kiri, dorong ke kiri (negatif 10)
                float arah = (hit.transform.position.x > transform.position.x) ? 10f : -10f;
                rumput.HitByShockwave(arah);
                continue; // Lanjut ke objek berikutnya di dalam loop
            }

            DestructibleObject trash = hit.GetComponent<DestructibleObject>();
            if (trash != null)
            {
                trash.DestroyInstantly();
                continue;
            }

            PlayerHealth ph = hit.GetComponent<PlayerHealth>();
            if (ph == null) continue;

            // Jangan damage player yang sudah mati — mencegah ledakan
            // susulan mengganggu animasi kematian atau memicu event ganda.
            if (ph.IsDead) continue;

            // I-Frame: player yang sedang dash tidak terkena ledakan bom
            PlayerDash dash = hit.GetComponent<PlayerDash>();
            if (dash != null && dash.IsDashing) continue;

            ph.TakeDamage(damage, DeathCause.HitObstacle);
            ApplyPlayerKnockback(hit.transform);
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }

    private void ApplyPlayerKnockback(Transform playerTransform)
    {
        if (playerTransform == null)
            return;

        PlayerKnockback knockback = playerTransform.GetComponent<PlayerKnockback>();
        if (knockback == null)
            return;

        Vector2 knockbackDirection = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
        if (knockbackDirection.sqrMagnitude <= 0.0001f)
            knockbackDirection = Vector2.up;

        knockbackDirection.y += upwardKnockbackBias;
        knockback.ApplyKnockback(knockbackDirection.normalized, knockbackForce, knockbackDuration);
    }

    private void PlayConfiguredSfx(AudioClip clip, Vector3? worldPosition = null)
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
            sfxMinDistance,
            sfxMaxDistance);
    }
}
