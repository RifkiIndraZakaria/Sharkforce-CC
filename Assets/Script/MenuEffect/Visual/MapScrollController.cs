using UnityEngine;
using UnityEngine.EventSystems;

public class MapScrollController : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public static MapScrollController Instance { get; private set; } // Tambahan Singleton

    [Header("References")]
    [SerializeField] private RectTransform mapContent;

    [Header("Drag Setting")]
    [SerializeField] private float dragSpeed = 1f;
    [SerializeField] private float minX = -2000f;
    [SerializeField] private float maxX = 0f;
    [SerializeField] private float inertiaMult = 0.92f;

    [Header("Zoom Setting")]
    [SerializeField] private float zoomScale = 1.3f; // Seberapa besar zoomnya
    [SerializeField] private float zoomDuration = 0.4f;
    [SerializeField] private float focusOffsetX = 200f; // Geser map ke kiri agar tidak tertutup info panel
    [SerializeField] private float focusOffsetY = 0f;

    private Vector2 lastDragPos;
    private Vector2 velocity;
    private bool isDragging;

    private Vector3 originalScale;
    private float originalY;
    private Coroutine zoomCoroutine;
    private bool isFocused = false; // Jika true, matikan fungsi drag

    private void Awake()
    {
        Instance = this;
        originalScale = mapContent.localScale;
        originalY = mapContent.anchoredPosition.y;
    }

    private void Update()
    {
        if (isDragging || isFocused) return; // Jangan terapkan inersia saat zoom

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
        if (isFocused) return; // Kunci layar saat sedang fokus level
        isDragging = true;
        lastDragPos = eventData.position;
        velocity = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isFocused) return; // Kunci layar saat sedang fokus level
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

    // --- FUNGSI ZOOM BARU ---
    public void FocusOnNode(RectTransform nodeRect)
    {
        isFocused = true;
        velocity = Vector2.zero; // Hentikan luncuran
        if (zoomCoroutine != null) StopCoroutine(zoomCoroutine);
        zoomCoroutine = StartCoroutine(ZoomRoutine(nodeRect.anchoredPosition, zoomScale, true));
    }

    public void ResetFocus()
    {
        isFocused = false;
        if (zoomCoroutine != null) StopCoroutine(zoomCoroutine);
        zoomCoroutine = StartCoroutine(ZoomRoutine(mapContent.anchoredPosition, 1f, false));
    }

    private System.Collections.IEnumerator ZoomRoutine(Vector2 targetNodePos, float targetScale, bool zoomingIn)
    {
        float elapsed = 0f;
        Vector3 startScale = mapContent.localScale;
        Vector3 endScale = originalScale * targetScale;

        Vector2 startPos = mapContent.anchoredPosition;
        Vector2 endPos;

        if (zoomingIn)
        {
            // Menghitung target agar node berada di tengah, tapi sedikit digeser ke kiri (dikurangi focusOffsetX)
            // agar node tidak tertutupi oleh panel informasi yang muncul di kanan
            float targetX = (-targetNodePos.x * targetScale) - focusOffsetX;
            float targetY = (-targetNodePos.y * targetScale) + focusOffsetY;
            endPos = new Vector2(targetX, targetY);
        }
        else
        {
            // Saat kembali, pastikan posisi tidak keluar batas
            endPos = new Vector2(Mathf.Clamp(startPos.x, minX, maxX), originalY);
        }

        while (elapsed < zoomDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / zoomDuration);
            float e = 1f - Mathf.Pow(1f - t, 3f); // Animasi smooth ease-out

            mapContent.localScale = Vector3.Lerp(startScale, endScale, e);
            mapContent.anchoredPosition = Vector2.Lerp(startPos, endPos, e);
            yield return null;
        }

        mapContent.localScale = endScale;
        mapContent.anchoredPosition = endPos;
    }
}