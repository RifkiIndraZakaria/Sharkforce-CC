using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PlayerDash : MonoBehaviour
{
    private HashSet<DestructibleObject> hitObjectsThisDash = new HashSet<DestructibleObject>();
    private HashSet<CrabEnemy> hitCrabsThisDash = new HashSet<CrabEnemy>();
    private HashSet<IDamageable> damageablesHitThisDash = new HashSet<IDamageable>();

    [Header("Dash")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 1f;
    [SerializeField] private int dashDamage = 1;

    [Header("Sfx")]
    [SerializeField] private AudioClip sfxBite;
    [SerializeField] private AudioClip sfxDash;

    [Header("Interaction")]
    [SerializeField] private LayerMask trashLayerMask;
    [SerializeField] private LayerMask enemyLayerMask;
    [SerializeField] private float dashHitRadius = 0.35f;

    private Rigidbody2D rb;
    private PlayerFollowMouse movement;
    private PlayerHealth playerHealth;

    private bool isDashing = false;
    private float dashTimer = 0f;
    private float cooldownTimer = 0f;
    private Vector2 dashDirection;
    private Vector2 lastDashPosition;
    private int baseDashDamage;

    public bool IsDashing => isDashing;
    public int DashDamage => dashDamage;

    private void Awake()
    {
        baseDashDamage = dashDamage;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerFollowMouse>();
        playerHealth = GetComponent<PlayerHealth>();

        if (trashLayerMask == 0)
            trashLayerMask = LayerMask.GetMask("Trash");

        if (enemyLayerMask == 0)
            enemyLayerMask = LayerMask.GetMask("Enemy");
    }

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (Mouse.current.rightButton.isPressed && cooldownTimer <= 0f && !isDashing)
            StartDash();
    }

    void FixedUpdate()
    {
        if (!isDashing) return;

        Vector2 currentPosition = rb.position;
        SweepDashHits(lastDashPosition, currentPosition);
        lastDashPosition = currentPosition;

        dashTimer -= Time.fixedDeltaTime;

        if (dashTimer <= 0f)
        {
            StopDash();
            return;
        }

        rb.linearVelocity = dashDirection * dashSpeed;
    }

    void StartDash()
    {
        TutorialManager.Instance?.ReportDash();

        hitObjectsThisDash.Clear();
        hitCrabsThisDash.Clear();
        damageablesHitThisDash.Clear();
        isDashing = true;
        dashTimer = dashDuration;
        cooldownTimer = dashCooldown;
        lastDashPosition = rb.position;

        Camera cam = Camera.main;
        Vector3 mouseWorld = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mouseWorld.z = transform.position.z;

        dashDirection = ((Vector2)mouseWorld - (Vector2)transform.position).normalized;
        SoundManager.Instance?.PlaySFX(sfxDash);

        GetComponent<PlayerAnimator>().TriggerBite();
        SoundManager.Instance?.PlaySFX(sfxBite);
        playerHealth?.OnDash();

        movement.enabled = false;
    }

    void StopDash()
    {
        isDashing = false;
        rb.linearVelocity = Vector2.zero;
        movement.enabled = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHitTrash(other, other.ClosestPoint(transform.position));
        TryHitCrab(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Vector2 hitPoint = collision.contactCount > 0
            ? collision.GetContact(0).point
            : collision.collider.ClosestPoint(transform.position);

        TryHitTrash(collision.collider, hitPoint);
        TryHitCrab(collision.collider);
    }

    private void TryHitTrash(Collider2D other, Vector2 hitPoint)
    {
        if (!isDashing || other == null) return;

        DestructibleObject obj = other.GetComponentInParent<DestructibleObject>();
        if (obj == null)
            obj = other.GetComponent<DestructibleObject>();

        if (obj == null || hitObjectsThisDash.Contains(obj)) return;
        if (!IsTrashTarget(other.gameObject, obj.gameObject)) return;

        hitObjectsThisDash.Add(obj);
        TryHitDamageable(obj, hitPoint);
    }

    private bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }

    private bool IsTrashTarget(GameObject hitObject, GameObject rootObject)
    {
        return IsInLayerMask(hitObject.layer, trashLayerMask)
            || IsInLayerMask(rootObject.layer, trashLayerMask);
    }

    private void TryHitCrab(Collider2D other)
    {
        if (!isDashing || other == null) return;

        CrabEnemy crab = other.GetComponentInParent<CrabEnemy>();
        if (crab == null)
            crab = other.GetComponent<CrabEnemy>();

        if (crab == null || hitCrabsThisDash.Contains(crab)) return;
        if (!IsEnemyTarget(other.gameObject, crab.gameObject)) return;

        hitCrabsThisDash.Add(crab);
        TryHitDamageable(crab, other.ClosestPoint(transform.position));
    }

    private bool IsEnemyTarget(GameObject hitObject, GameObject rootObject)
    {
        return IsInLayerMask(hitObject.layer, enemyLayerMask)
            || IsInLayerMask(rootObject.layer, enemyLayerMask);
    }

    private void TryHitDamageable(IDamageable damageable, Vector2 hitPoint)
    {
        if (!isDashing || damageable == null) return;
        if (damageablesHitThisDash.Contains(damageable)) return;

        damageablesHitThisDash.Add(damageable);
        damageable.ReceiveHit(new HitData(
            gameObject,
            gameObject,
            dashDamage,
            hitPoint,
            dashDirection,
            HitSourceType.PlayerDash
        ));
    }

    private void SweepDashHits(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        float distance = delta.magnitude;

        if (distance <= 0.001f)
        {
            SweepDashHitsAtPoint(to);
            return;
        }

        int combinedMask = trashLayerMask.value | enemyLayerMask.value;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(from, dashHitRadius, delta.normalized, distance, combinedMask);

        foreach (var hit in hits)
        {
            if (hit.collider == null) continue;

            TryHitTrash(hit.collider, hit.point);
            TryHitCrab(hit.collider);
        }
    }

    private void SweepDashHitsAtPoint(Vector2 point)
    {
        int combinedMask = trashLayerMask.value | enemyLayerMask.value;
        Collider2D[] hits = Physics2D.OverlapCircleAll(point, dashHitRadius, combinedMask);

        foreach (var hit in hits)
        {
            if (hit == null) continue;

            TryHitTrash(hit, hit.ClosestPoint(point));
            TryHitCrab(hit);
        }
    }

    public void ForceStopDash()
    {
        isDashing = false;
        dashTimer = 0f;
        movement.enabled = true;
    }

    public void ApplyAttackUpgrade(int upgradeLevel, int damagePerLevel)
    {
        dashDamage = baseDashDamage + Mathf.Max(0, upgradeLevel) * Mathf.Max(0, damagePerLevel);
    }
}
