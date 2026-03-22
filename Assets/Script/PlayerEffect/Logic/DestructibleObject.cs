using UnityEngine;
using System.Collections;

public class DestructibleObject : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private TrashObjectData data;

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;

    private int currentHealth;
    private bool isDestroyed = false;
    private bool isInWater = false;
    private Vector2 startPosition;
    private Color originalColor;
    private Coroutine shakeCoroutine;
    private Coroutine bubbleCoroutine;
    private GameObject activeBubbleParticle;

    private void Awake()
    {
        currentHealth = data.maxHealth;
        startPosition = transform.position;
        originalColor = spriteRenderer.color;

        if (rb == null) rb = GetComponent<Rigidbody2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Deteksi masuk air
        if (other.CompareTag("Water"))
        {
            isInWater = true;
            StartSinking();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Water"))
        {
            isInWater = false;
            StopSinking();
        }
    }

    // ==============================
    // Hit & Destroy
    // ==============================

    public void TakeHit()
    {
        if (isDestroyed) return;

        currentHealth--;

        // Efek hit
        StartCoroutine(FlashEffect());
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeEffect());

        // Spawn partikel hit
        if (data.hitParticlePrefab != null)
            Instantiate(data.hitParticlePrefab, transform.position,
                        Quaternion.identity);

        //Debug.Log("hit muncul");

        // Sound
        SoundManager.Instance?.PlaySFX(data.hitSound);

        if (currentHealth <= 0)
            Destroy();
    }

    private void Destroy()
    {
        TutorialManager.Instance?.ReportDestroyObject(data.objectName);

        if (isDestroyed) return;
        isDestroyed = true;

        // Hentikan bubble sebelum destroy object
        if (bubbleCoroutine != null)
            StopCoroutine(bubbleCoroutine);

        // Hapus bubble yang masih aktif
        if (activeBubbleParticle != null)
            Destroy(activeBubbleParticle);

        GameManager.Instance?.AddTrash(data.objectName);
        CameraShake.Instance?.Shake(data.shakeDuration, data.shakeMagnitude * 2f);

        if (data.destroyParticlePrefab != null)
            Instantiate(data.destroyParticlePrefab, transform.position,
                        Quaternion.identity);

        SoundManager.Instance?.PlaySFX(data.destroySound);
        Destroy(gameObject);
    }

    // ==============================
    // Efek Hit
    // ==============================

    private IEnumerator FlashEffect()
    {
        // Flash putih
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(data.flashDuration);
        spriteRenderer.color = originalColor;
    }

    private IEnumerator ShakeEffect()
    {
        Vector3 originalPos = transform.localPosition;
        float elapsed = 0f;

        while (elapsed < data.shakeDuration)
        {
            elapsed += Time.deltaTime;

            float x = Random.Range(-1f, 1f) * data.shakeMagnitude;
            float y = Random.Range(-1f, 1f) * data.shakeMagnitude;

            transform.localPosition = originalPos + new Vector3(x, y, 0f);
            yield return null;
        }

        transform.localPosition = originalPos;
    }

    // ==============================
    // Tenggelam
    // ==============================

    private void StartSinking()
    {
        // Matikan physics, kontrol manual
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        // Spawn bubble
        if (data.bubbleParticlePrefab != null)
            bubbleCoroutine = StartCoroutine(SpawnBubbles());

        StartCoroutine(SinkMovement());
        //Debug.Log("bubble muncul");
    }

    private void StopSinking()
    {
        if (bubbleCoroutine != null)
            StopCoroutine(bubbleCoroutine);

        // Hapus bubble yang masih aktif saat keluar air
        if (activeBubbleParticle != null)
            Destroy(activeBubbleParticle);
    }

    private IEnumerator SinkMovement()
    {
        float elapsed = 0f;

        while (isInWater && !isDestroyed)
        {
            elapsed += Time.deltaTime;

            // Turun perlahan
            float newY = transform.position.y - data.sinkSpeed * Time.deltaTime;

            // Goyang kiri kanan
            float newX = startPosition.x + Mathf.Sin(elapsed
                         * data.sinkFrequencyX) * data.sinkAmplitudeX;

            transform.position = new Vector3(newX, newY,
                                             transform.position.z);

            yield return null;
        }
    }

    private IEnumerator SpawnBubbles()
    {
        while (isInWater && !isDestroyed)
        {
            // Hapus bubble lama sebelum spawn baru
            if (activeBubbleParticle != null)
                Destroy(activeBubbleParticle);

            Vector3 bubblePos = transform.position + new Vector3(
                Random.Range(-0.3f, 0.3f), 0.2f, 0f
            );

            activeBubbleParticle = Instantiate(data.bubbleParticlePrefab,
                                   bubblePos, Quaternion.identity);

            // Interval lebih panjang — kurangi jumlah bubble
            yield return new WaitForSeconds(Random.Range(1f, 2f));
        }
    }
}