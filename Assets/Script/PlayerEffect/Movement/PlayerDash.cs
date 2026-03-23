using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic; // tambahkan ini

public class PlayerDash : MonoBehaviour
{
    private HashSet<DestructibleObject> hitObjectsThisDash = new HashSet<DestructibleObject>();

    [Header("Dash")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.15f;  // berapa lama dash berlangsung
    public float dashCooldown = 1f;     // jeda sebelum bisa dash lagi

    [Header("Sfx")]
    [SerializeField] private AudioClip sfxBite;
    [SerializeField] private AudioClip sfxDash;

    private Rigidbody2D rb;
    private PlayerFollowMouse movement; // referensi ke script movement
    private PlayerHealth playerHealth;

    private bool isDashing = false;
    private float dashTimer = 0f;
    private float cooldownTimer = 0f;
    private Vector2 dashDirection;

    public bool IsDashing => isDashing;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerFollowMouse>();
        playerHealth = GetComponent<PlayerHealth>(); // tambahkan ini
    }

    void Update()
    {
        // Hitung cooldown
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        // Input dash — klik kanan atau Space
        if (Mouse.current.rightButton.isPressed && cooldownTimer <= 0f && !isDashing)
            StartDash();
    }

    void FixedUpdate()
    {
        if (!isDashing) return;

        dashTimer -= Time.fixedDeltaTime;

        if (dashTimer <= 0f)
        {
            StopDash();
            return;
        }

        // Selama dash, override velocity dari script movement
        rb.linearVelocity = dashDirection * dashSpeed;
    }

    void StartDash()
    {
        TutorialManager.Instance?.ReportDash();

        hitObjectsThisDash.Clear(); // reset tiap dash baru
        isDashing = true;
        dashTimer = dashDuration;
        cooldownTimer = dashCooldown;

        // Arah dash = arah mouse dari posisi player
        Camera cam = Camera.main;
        Vector3 mouseWorld = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mouseWorld.z = transform.position.z;

        dashDirection = ((Vector2)mouseWorld - (Vector2)transform.position).normalized;
        SoundManager.Instance?.PlaySFX(sfxDash);

        // Trigger animasi bite bersamaan dengan dash
        GetComponent<PlayerAnimator>().TriggerBite();
        SoundManager.Instance?.PlaySFX(sfxBite);
        playerHealth?.OnDash();

        // Beritahu script movement untuk berhenti sementara
        movement.enabled = false;
    }

    void StopDash()
    {
        isDashing = false;
        rb.linearVelocity = Vector2.zero;

        // Aktifkan kembali script movement
        movement.enabled = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isDashing) return;
        if (other.gameObject.layer != LayerMask.NameToLayer("Trash")) return;

        DestructibleObject obj = other.GetComponent<DestructibleObject>();
        if (obj != null && !hitObjectsThisDash.Contains(obj))
        {
            hitObjectsThisDash.Add(obj);
            obj.TakeHit();
            //Debug.Log("Hit: " + other.gameObject.name);
        }
    }

    // Tambahkan method
    public void ForceStopDash()
    {
        isDashing = false;
        dashTimer = 0f;
        movement.enabled = true;
    }
}
