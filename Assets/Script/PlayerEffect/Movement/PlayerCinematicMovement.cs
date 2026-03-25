using UnityEngine;
using System.Collections;

public class PlayerCinematicMovement : MonoBehaviour
{
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    // Fungsi ini bisa dipanggil dari script manapun yang butuh menggerakkan player
    public IEnumerator MoveToPosition(Vector3 targetPosition, float duration)
    {
        Vector3 startPosition = transform.position;
        float elapsed = 0f;

        // Matikan velocity fisik agar tidak berbenturan dengan gaya dari script lain
        if (rb != null) rb.linearVelocity = Vector2.zero;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;

            // Smoothstep agar pergerakan terlihat natural (tidak kaku)
            t = t * t * (3f - 2f * t);

            transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        transform.position = targetPosition;
    }
}