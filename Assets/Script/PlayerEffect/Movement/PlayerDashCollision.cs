using UnityEngine;
using System.Collections;
using UnityEngine.UIElements;

public class PlayerDashCollision : MonoBehaviour
{
    [Header("Terpental")]
    [SerializeField] private float bounceForce = 8f;
    [SerializeField] private float bounceUpward = 2f;  // sedikit ke atas

    [Header("Stun")]
    [SerializeField] private float stunDuration = 0.8f;

    [Header("Flash")]
    [SerializeField] private Color flashColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] private float flashDuration = 0.15f;
    [SerializeField] private int flashCount = 3;

    [Header("Screen Shake")]
    [SerializeField] private float shakeDuration = 0.2f;
    [SerializeField] private float shakeMagnitude = 0.15f;

    [Header("Partikel")]
    [SerializeField] private GameObject impactParticlePrefab;

    [Header("Layer")]
    [SerializeField] private LayerMask wallLayer; // layer wall/ground
    [SerializeField] private AudioClip playerImpactSound;
    [SerializeField] private bool useDistanceBasedSfx = true;
    [SerializeField] private float sfxMinDistance = 2f;
    [SerializeField] private float sfxMaxDistance = 20f;

    private PlayerDash playerDash;
    private PlayerFollowMouse movement;
    private PlayerHealth playerHealth;
    private Rigidbody2D rb;
    private SpriteRenderer[] spriteRenderers;
    private PlayerReferenceBinder referenceBinder;

    private bool isStunned = false;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        playerDash = referenceBinder != null ? referenceBinder.PlayerDash : GetComponent<PlayerDash>();
        movement = referenceBinder != null ? referenceBinder.PlayerFollowMouse : GetComponent<PlayerFollowMouse>();
        playerHealth = referenceBinder != null ? referenceBinder.PlayerHealth : GetComponent<PlayerHealth>();
        rb = referenceBinder != null ? referenceBinder.PlayerRigidbody : GetComponent<Rigidbody2D>();
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        // Hanya proses saat dash
        if (playerDash == null || !playerDash.IsDashing) return;

        // Cek apakah menabrak wall layer
        if ((wallLayer.value & (1 << col.gameObject.layer)) == 0) return;

        // Ambil titik dan normal tabrakan
        ContactPoint2D contact = col.GetContact(0);
        Vector2 normal = contact.normal;
        Vector2 point = contact.point;

        PlayConfiguredSfx(playerImpactSound,transform.position);

        StartCoroutine(DashCollisionSequence(normal, point));

    }

    private IEnumerator DashCollisionSequence(Vector2 normal,
                                               Vector2 contactPoint)
    {
        if (playerDash == null || rb == null)
            yield break;

        // 1. Hentikan dash
        playerDash.ForceStopDash();

        // 2. Terpental
        Vector2 bounceDir = normal + Vector2.up * bounceUpward;
        rb.linearVelocity = bounceDir.normalized * bounceForce;

        // 3. Stun — nonaktifkan kontrol
        isStunned = true;
        movement.enabled = false;

        // 4. Screen shake
        CameraShake.Instance?.Shake(shakeDuration, shakeMagnitude);

        // 5. Spawn partikel di titik tabrakan
        if (impactParticlePrefab != null)
            Instantiate(impactParticlePrefab, contactPoint,
                        Quaternion.identity);

        // 6. Flash merah
        StartCoroutine(FlashEffect());

        // 7. Kurangi health saat menabrak
        playerHealth?.TakeDamage(10f, DeathCause.HitObstacle);

        // 8. Tunggu stun selesai
        yield return new WaitForSeconds(stunDuration);

        // 9. Pulihkan kontrol — HANYA jika player masih hidup
        isStunned = false;
        if (BossCinematic.Instance != null && BossCinematic.Instance.IsPlayingCinematic) yield break;
        if (playerHealth != null && playerHealth.IsDead) yield break;
        if (movement != null) movement.enabled = true;
        rb.linearVelocity = Vector2.zero;
    }

    private IEnumerator FlashEffect()
    {
        // Simpan warna asli semua sprite
        Color[] originalColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            originalColors[i] = spriteRenderers[i].color;

        for (int f = 0; f < flashCount; f++)
        {
            // Flash merah
            foreach (var sr in spriteRenderers)
                sr.color = flashColor;

            yield return new WaitForSeconds(flashDuration);

            // Kembali normal
            for (int i = 0; i < spriteRenderers.Length; i++)
                spriteRenderers[i].color = originalColors[i];

            yield return new WaitForSeconds(flashDuration);
        }
    }

    public bool IsStunned => isStunned;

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
