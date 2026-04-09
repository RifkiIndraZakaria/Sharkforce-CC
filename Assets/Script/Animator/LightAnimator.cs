using UnityEngine;

public class LightAnimator : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Quaternion originalRotation;

    [Header("Pengaturan Denyut (Opacity)")]
    public float pulseSpeed = 1.5f;
    [Range(0f, 1f)] public float minAlpha = 0.2f;
    [Range(0f, 1f)] public float maxAlpha = 0.6f;

    [Header("Pengaturan Ayunan (Rotasi)")]
    public float swaySpeed = 0.8f;
    public float swayAngle = 5f; // Seberapa jauh cahayanya miring ke kiri/kanan

    // Variabel acak agar jika ada banyak cahaya, bergeraknya tidak bersamaan
    private float randomTimeOffset;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
        originalRotation = transform.rotation;

        // Memberikan offset waktu acak untuk setiap pilar cahaya
        randomTimeOffset = Random.Range(0f, 100f);
    }

    void Update()
    {
        float time = Time.time + randomTimeOffset;

        // 1. Animasi Denyut (Mengubah Alpha)
        // Menghitung gelombang dari -1 ke 1, lalu diubah skalanya agar berada di antara minAlpha dan maxAlpha
        float alphaWave = Mathf.Sin(time * pulseSpeed);
        float currentAlpha = Mathf.Lerp(minAlpha, maxAlpha, (alphaWave + 1f) / 2f);

        Color newColor = originalColor;
        newColor.a = currentAlpha;
        spriteRenderer.color = newColor;

        // 2. Animasi Ayunan (Rotasi Z)
        float rotationWave = Mathf.Sin(time * swaySpeed) * swayAngle;
        transform.rotation = originalRotation * Quaternion.Euler(0, 0, rotationWave);
    }
}