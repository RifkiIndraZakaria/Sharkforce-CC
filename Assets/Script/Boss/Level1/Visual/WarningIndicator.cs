using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class WarningIndicator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform indicatorRect;
    [SerializeField] private Image indicatorImage;

    [Header("Animasi")]
    [SerializeField] private float pulseDuration = 0.4f;
    [SerializeField] private float minScale = 0.8f;
    [SerializeField] private float maxScale = 1.2f;

    [Header("Batas & Jarak Layar")]
    [SerializeField] private float edgePadding = 60f; // Jarak dari tepi layar

    // --- TAMBAHAN BARU ---
    [Tooltip("Jarak minimal peringatan dari tengah layar (agar tidak menempel dengan player)")]
    [SerializeField] private float minDistanceFromCenter = 250f;

    private Transform targetTransform; // posisi serangan di world
    private Camera mainCamera;
    private Coroutine pulseCoroutine;
    private bool isActive = false;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    public void Initialize(Transform target, Color color)
    {
        targetTransform = target;
        indicatorImage.color = color;
        isActive = true;

        pulseCoroutine = StartCoroutine(PulseAnimation());
    }

    public void InitializeAtPosition(Vector3 worldPos, Color color)
    {
        GameObject dummy = new GameObject("WarningTarget");
        dummy.transform.position = worldPos;
        Initialize(dummy.transform, color);
        Destroy(dummy, 5f);
    }

    private void Update()
    {
        if (!isActive || targetTransform == null) return;
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        Vector3 screenPos = mainCamera.WorldToScreenPoint(targetTransform.position);
        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        Vector2 center = screenSize / 2f;

        // Hitung arah dari tengah layar ke posisi target
        Vector2 direction = new Vector2(
            screenPos.x - center.x,
            screenPos.y - center.y
        );

        // Jika target tepat berada di tengah player, arahkan ke atas secara default
        if (direction == Vector2.zero)
            direction = Vector2.up;

        direction.Normalize();

        // 1. SOLUSI POSISI TEGAK: Hapus rotasi matematika, paksa selalu tegak lurus (0 derajat)
        indicatorRect.rotation = Quaternion.identity;

        // Hitung posisi di tepi layar
        Vector2 edgePos = GetEdgePosition(direction, screenSize);
        Vector2 finalAnchoredPos = edgePos - center;

        // 2. SOLUSI JARAK AMAN: Pastikan jaraknya tidak lebih dekat dari batas minimum
        if (finalAnchoredPos.magnitude < minDistanceFromCenter)
        {
            // Dorong posisinya menjauh dari tengah sesuai jarak minimal
            finalAnchoredPos = direction * minDistanceFromCenter;
        }

        indicatorRect.anchoredPosition = finalAnchoredPos;
    }

    private Vector2 GetEdgePosition(Vector2 direction, Vector2 screenSize)
    {
        float halfW = screenSize.x / 2f - edgePadding;
        float halfH = screenSize.y / 2f - edgePadding;

        // Cari titik perpotongan garis arah dengan tepi layar
        float absX = Mathf.Abs(direction.x);
        float absY = Mathf.Abs(direction.y);

        Vector2 edgePos;

        if (absX * halfH > absY * halfW)
        {
            // Mengenai tepi kiri atau kanan
            float scale = halfW / absX;
            edgePos = new Vector2(
                direction.x * scale + screenSize.x / 2f,
                direction.y * scale + screenSize.y / 2f
            );
        }
        else
        {
            // Mengenai tepi atas atau bawah
            float scale = halfH / absY;
            edgePos = new Vector2(
                direction.x * scale + screenSize.x / 2f,
                direction.y * scale + screenSize.y / 2f
            );
        }

        return edgePos;
    }

    private IEnumerator PulseAnimation()
    {
        while (isActive)
        {
            float elapsed = 0f;
            while (elapsed < pulseDuration / 2f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (pulseDuration / 2f);
                float s = Mathf.Lerp(minScale, maxScale, t);
                indicatorRect.localScale = Vector3.one * s;
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < pulseDuration / 2f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (pulseDuration / 2f);
                float s = Mathf.Lerp(maxScale, minScale, t);
                indicatorRect.localScale = Vector3.one * s;
                yield return null;
            }
        }
    }

    public void Hide()
    {
        isActive = false;
        if (pulseCoroutine != null)
            StopCoroutine(pulseCoroutine);
        Destroy(gameObject);
    }
}