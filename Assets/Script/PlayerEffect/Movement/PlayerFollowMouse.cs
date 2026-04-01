using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerFollowMouse : MonoBehaviour
{
    private const float DefaultMaxSpeed = 6f;

    [Header("Debug")]
    [SerializeField] private bool debugMouseTracking = false;
    [SerializeField] private bool debugSpeedChanges = true;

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
    private PlayerReferenceBinder referenceBinder;

    [HideInInspector] public bool isInWater = false;

    private void Awake()
    {
        EnsureValidSpeedConfig();
        baseMaxSpeed = maxSpeed;
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        ResolveReferences();
    }

    private void OnEnable()
    {
        EnsureValidSpeedConfig();
        currentVelocity = Vector2.zero;
        ResolveReferences();

        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    private void OnValidate()
    {
        EnsureValidSpeedConfig();
    }

    private void Start()
    {
        if (rb != null)
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            ResolveReferences();
            if (rb == null)
                return;
        }

        if (!TryGetMouseWorldPosition(out Vector2 mousePos))
        {
            rb.linearVelocity = isInWater ? Vector2.zero : new Vector2(0f, rb.linearVelocity.y);
            currentVelocity = rb.linearVelocity;
            return;
        }

        float distance = Vector2.Distance(rb.position, mousePos);

        if (isInWater)
            HandleWaterMovement(mousePos, distance);
        else
            HandleAirMovement(mousePos, distance);
    }

    private void HandleWaterMovement(Vector2 mousePos, float distance)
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

    private void HandleAirMovement(Vector2 mousePos, float distance)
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

    public Vector2 GetMouseWorldPosition()
    {
        if (!TryGetMouseWorldPosition(out Vector2 worldPos))
            return rb != null ? rb.position : (Vector2)transform.position;

        return worldPos;
    }

    public bool TryGetMouseWorldPosition(out Vector2 worldPosition)
    {
        if (!TryGetMouseScreenPosition(out Vector3 mouseScreen))
        {
            worldPosition = rb != null ? rb.position : (Vector2)transform.position;
            if (debugMouseTracking)
                Debug.LogWarning("[PlayerFollowMouse] Mouse position tidak tersedia. Cek Active Input Handling dan device mouse.", this);
            return false;
        }

        if (mainCamera == null)
            ResolveMainCamera();

        if (mainCamera == null)
        {
            worldPosition = rb != null ? rb.position : (Vector2)transform.position;
            if (debugMouseTracking)
                Debug.LogWarning("[PlayerFollowMouse] Camera untuk konversi mouse tidak ditemukan.", this);
            return false;
        }

        Vector3 worldPos = mainCamera.ScreenToWorldPoint(mouseScreen);
        worldPos.z = transform.position.z;
        worldPosition = new Vector2(worldPos.x, worldPos.y);
        return true;
    }

    public Vector2 GetCurrentVelocity()
    {
        return currentVelocity;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, deadZoneRadius);
    }

    public void ApplySpeedUpgrade(int upgradeLevel, float speedPerLevel)
    {
        EnsureValidSpeedConfig();
        baseMaxSpeed = Mathf.Max(baseMaxSpeed, DefaultMaxSpeed);
        float previousSpeed = maxSpeed;
        maxSpeed = baseMaxSpeed + Mathf.Max(0, upgradeLevel) * Mathf.Max(0f, speedPerLevel);
        LogSpeedChange("ApplySpeedUpgrade", previousSpeed, maxSpeed,
            $"base={baseMaxSpeed:F2}, level={upgradeLevel}, perLevel={speedPerLevel:F2}");
    }

    private void EnsureValidSpeedConfig()
    {
        if (maxSpeed <= 0f)
        {
            float previousSpeed = maxSpeed;
            maxSpeed = DefaultMaxSpeed;
            Debug.LogWarning("[PlayerFollowMouse] maxSpeed <= 0 terdeteksi. Nilai dipulihkan ke default 6. Cek nilai prefab Player.", this);
            LogSpeedChange("EnsureValidSpeedConfig", previousSpeed, maxSpeed, "auto-restore default");
        }

        if (baseMaxSpeed <= 0f)
            baseMaxSpeed = maxSpeed;
    }

    public void SetMaxSpeed(float newMaxSpeed, string source, string details = "")
    {
        EnsureValidSpeedConfig();
        float previousSpeed = maxSpeed;
        maxSpeed = Mathf.Max(0.01f, newMaxSpeed);
        LogSpeedChange(source, previousSpeed, maxSpeed, details);
    }

    private void LogSpeedChange(string source, float previousSpeed, float newSpeed, string details)
    {
        if (!debugSpeedChanges)
            return;

        Debug.Log(
            $"[PlayerFollowMouse] Speed changed by {source} | {previousSpeed:F2} -> {newSpeed:F2} | {details} | frame={Time.frameCount} | object={name}",
            this
        );
    }

    private void ResolveReferences()
    {
        if (referenceBinder == null)
            referenceBinder = GetComponent<PlayerReferenceBinder>();

        if (rb == null)
            rb = referenceBinder != null
                ? referenceBinder.PlayerRigidbody
                : GetComponent<Rigidbody2D>();

        ResolveMainCamera();
    }

    private void ResolveMainCamera()
    {
        mainCamera = referenceBinder != null
            ? referenceBinder.MainCamera
            : null;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            mainCamera = FindFirstObjectByType<Camera>();
    }

    private bool TryGetMouseScreenPosition(out Vector3 mouseScreen)
    {
        if (Mouse.current != null)
        {
            mouseScreen = Mouse.current.position.ReadValue();
            return true;
        }

        Vector3 legacyMousePosition = Input.mousePosition;
        if (legacyMousePosition != Vector3.zero)
        {
            mouseScreen = legacyMousePosition;
            return true;
        }

        mouseScreen = Vector3.zero;
        return false;
    }
}
