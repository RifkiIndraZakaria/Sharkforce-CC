using UnityEngine;
using UnityEngine.EventSystems;

public class MapScrollController : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("References")]
    [SerializeField] private RectTransform mapContent; // parent semua node dan garis

    [Header("Setting")]
    [SerializeField] private float dragSpeed = 1f;
    [SerializeField] private float minX = -2000f; // batas kiri
    [SerializeField] private float maxX = 0f;     // batas kanan
    [SerializeField] private float inertiaMult = 0.92f;  // efek meluncur setelah drag

    private Vector2 lastDragPos;
    private Vector2 velocity;
    private bool isDragging;

    private void Update()
    {
        if (isDragging) return;

        // Efek inersia setelah drag dilepas
        if (velocity.magnitude > 0.1f)
        {
            velocity *= inertiaMult;
            Vector2 pos = mapContent.anchoredPosition;
            pos.x += velocity.x * Time.deltaTime;
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            mapContent.anchoredPosition = pos;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
        lastDragPos = eventData.position;
        velocity = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 delta = eventData.position - lastDragPos;
        lastDragPos = eventData.position;
        velocity = delta;

        Vector2 pos = mapContent.anchoredPosition;
        pos.x += delta.x * dragSpeed;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        mapContent.anchoredPosition = pos;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    // Auto scroll ke posisi level tertentu
    public void ScrollToLevel(Vector2 levelMapPosition)
    {
        StartCoroutine(SmoothScrollTo(levelMapPosition));
    }

    private System.Collections.IEnumerator SmoothScrollTo(Vector2 target)
    {
        float elapsed = 0f;
        float duration = 0.5f;
        Vector2 start = mapContent.anchoredPosition;
        Vector2 end = new Vector2(
            Mathf.Clamp(-target.x + Screen.width / 2f, minX, maxX),
            mapContent.anchoredPosition.y
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float e = 1f - Mathf.Pow(1f - t, 3f);
            mapContent.anchoredPosition = Vector2.Lerp(start, end, e);
            yield return null;
        }

        mapContent.anchoredPosition = end;
    }
}