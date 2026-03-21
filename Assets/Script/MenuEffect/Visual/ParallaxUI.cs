using UnityEngine;
using UnityEngine.InputSystem;

public class ParallaxUI : MonoBehaviour
{
    [SerializeField] private float parallaxMultiplier = 0.02f;
    [SerializeField] private float smoothSpeed = 5f;  // kecepatan mengikuti mouse
    [SerializeField] private bool invertX = false;
    [SerializeField] private bool invertY = false;

    private RectTransform rectTransform;
    private Vector2 originalPosition;
    private Vector2 screenCenter;
    private Vector2 targetPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        originalPosition = rectTransform.anchoredPosition;
        targetPosition = originalPosition;
    }

    private void Start()
    {
        screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
    }

    private void Update()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Vector2 offset = mousePos - screenCenter;

        float moveX = offset.x * parallaxMultiplier * (invertX ? -1f : 1f);
        float moveY = offset.y * parallaxMultiplier * (invertY ? -1f : 1f);

        // Hitung posisi target
        targetPosition = originalPosition + new Vector2(moveX, moveY);

        // Lerp dari posisi sekarang ke target — halus tidak kaku
        rectTransform.anchoredPosition = Vector2.Lerp(
            rectTransform.anchoredPosition,
            targetPosition,
            Time.deltaTime * smoothSpeed
        );
    }
}
