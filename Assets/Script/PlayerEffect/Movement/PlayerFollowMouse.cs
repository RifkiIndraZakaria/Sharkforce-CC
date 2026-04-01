using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFollowMouse : MonoBehaviour
{
    [Header("Movement")]
    public float maxSpeed = 6f;
    public float deadZoneRadius = 0.8f;

    [Header("Feel")]
    [Range(0f, 1f)]
    public float acceleration = 0.08f;
    [Range(0f, 1f)]
    public float deceleration = 0.06f;

    private Camera mainCamera;
    private Rigidbody2D rb;
    private Vector2 currentVelocity = Vector2.zero;
    private float baseMaxSpeed;

    [HideInInspector] public bool isInWater = false;

    private void Awake()
    {
        baseMaxSpeed = maxSpeed;
    }

    void Start()
    {
        mainCamera = Camera.main;
        rb = GetComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void FixedUpdate()
    {
        Vector2 mousePos = GetMouseWorldPosition();
        float distance = Vector2.Distance(rb.position, mousePos);

        if (isInWater)
            HandleWaterMovement(mousePos, distance);
        else
            HandleAirMovement(mousePos, distance);
    }

    void HandleWaterMovement(Vector2 mousePos, float distance)
    {
        if (distance > deadZoneRadius)
        {
            Vector2 direction = (mousePos - rb.position).normalized;
            Vector2 targetVelocity = direction * maxSpeed;
            currentVelocity = Vector2.Lerp(currentVelocity, targetVelocity, acceleration);
        }
        else
        {
            currentVelocity = Vector2.Lerp(currentVelocity, Vector2.zero, deceleration);
        }

        rb.linearVelocity = currentVelocity;
    }

    void HandleAirMovement(Vector2 mousePos, float distance)
    {
        if (distance > deadZoneRadius)
        {
            Vector2 direction = (mousePos - rb.position).normalized;
            float targetVelX = direction.x * maxSpeed;
            currentVelocity.x = Mathf.Lerp(currentVelocity.x, targetVelX, acceleration);
        }
        else
        {
            currentVelocity.x = Mathf.Lerp(currentVelocity.x, 0f, deceleration);
        }

        currentVelocity.y = rb.linearVelocity.y;
        rb.linearVelocity = currentVelocity;
    }

    // ── DIUBAH: private → public ──────────────────────────────────
    // PlayerAnimator butuh posisi mouse world untuk menentukan
    // arah hadap berdasarkan mouse, bukan velocity.
    public Vector2 GetMouseWorldPosition()
    {
        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        Vector3 worldPos = mainCamera != null
            ? mainCamera.ScreenToWorldPoint(mouseScreen)
            : Camera.main.ScreenToWorldPoint(mouseScreen);
        worldPos.z = transform.position.z;
        return new Vector2(worldPos.x, worldPos.y);
    }

    public Vector2 GetCurrentVelocity()
    {
        return currentVelocity;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, deadZoneRadius);
    }

    public void ApplySpeedUpgrade(int upgradeLevel, float speedPerLevel)
    {
        maxSpeed = baseMaxSpeed + Mathf.Max(0, upgradeLevel) * Mathf.Max(0f, speedPerLevel);
    }
}
