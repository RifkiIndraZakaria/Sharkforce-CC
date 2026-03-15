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

    // Diset oleh PlayerWaterPhysics
    [HideInInspector] public bool isInWater = false;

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
        {
            // Di air: kontrol penuh ke semua arah mengikuti mouse
            HandleWaterMovement(mousePos, distance);
        }
        else
        {
            // Di udara: hanya kontrol horizontal, gravitasi mengurus sumbu Y
            HandleAirMovement(mousePos, distance);
        }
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
            // Hanya ikuti mouse di sumbu X
            Vector2 direction = (mousePos - rb.position).normalized;
            float targetVelX = direction.x * maxSpeed;
            currentVelocity.x = Mathf.Lerp(currentVelocity.x, targetVelX, acceleration);
        }
        else
        {
            currentVelocity.x = Mathf.Lerp(currentVelocity.x, 0f, deceleration);
        }

        // Sumbu Y dibiarkan diurus gravitasi Unity — tidak di-override
        currentVelocity.y = rb.linearVelocity.y;
        rb.linearVelocity = currentVelocity;
    }

    Vector2 GetMouseWorldPosition()
    {
        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(mouseScreen);
        worldPos.z = transform.position.z;
        return new Vector2(worldPos.x, worldPos.y);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, deadZoneRadius);
    }

    // Tambahkan di PlayerFollowMouse.cs
    public Vector2 GetCurrentVelocity()
    {
        return currentVelocity;
    }

}
