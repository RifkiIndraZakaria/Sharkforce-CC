using UnityEngine;

public class RippleEffect : MonoBehaviour
{
    //[SerializeField] private float expandSpeed = 3f;
    [SerializeField] private float maxScale = 3f;
    [SerializeField] private float fadeDuration = 0.5f;

    private SpriteRenderer sr;
    private float timer = 0f;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float progress = timer / fadeDuration;

        // Scale membesar
        float currentScale = Mathf.Lerp(0f, maxScale, progress);
        transform.localScale = new Vector3(currentScale, currentScale * 0.3f, 1f);
        // scale Y dikecilkan supaya riak terlihat pipih horizontal

        // Fade out
        Color c = sr.color;
        c.a = Mathf.Lerp(1f, 0f, progress);
        sr.color = c;

        // Destroy setelah selesai
        if (progress >= 1f)
            Destroy(gameObject);
    }
}
