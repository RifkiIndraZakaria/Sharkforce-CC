using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PlayerDash : MonoBehaviour
{
    private const int DefaultDashDamage = 1;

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
    private PlayerAnimator playerAnimator;
    private PlayerStun playerStun;
    private PlayerKnockback playerKnockback;
    private PlayerDashCollision dashCollision;
    private PlayerReferenceBinder referenceBinder;

    private bool isDashing = false;
    private float dashTimer = 0f;
    private float cooldownTimer = 0f;
    private Vector2 dashDirection;
    private Vector2 lastDashPosition;
    private int baseDashDamage;
    [SerializeField] private bool debugDashInput = true;
    [SerializeField] private bool debugAttackChanges = true;

    public bool IsDashing => isDashing;
    public int DashDamage => dashDamage;

    private void Awake()
    {
        EnsureValidAttackConfig();
        baseDashDamage = dashDamage;
        referenceBinder = GetComponent<PlayerReferenceBinder>();

        Debug.Log(
            $"[PlayerDash] Awake snapshot | serializedDamage={dashDamage} | baseDashDamage={baseDashDamage} | debugAttackChanges={debugAttackChanges} | object={name}",
            this
        );
    }

    private void OnEnable()
    {
        EnsureValidAttackConfig();
    }

    private void OnValidate()
    {
        EnsureValidAttackConfig();
    }

    void Start()
    {
        rb = referenceBinder != null ? referenceBinder.PlayerRigidbody : GetComponent<Rigidbody2D>();
        movement = referenceBinder != null ? referenceBinder.PlayerFollowMouse : GetComponent<PlayerFollowMouse>();
        playerHealth = referenceBinder != null ? referenceBinder.PlayerHealth : GetComponent<PlayerHealth>();
        playerAnimator = referenceBinder != null ? referenceBinder.PlayerAnimator : GetComponent<PlayerAnimator>();
        playerStun = GetComponent<PlayerStun>();
        playerKnockback = GetComponent<PlayerKnockback>();
        dashCollision = GetComponent<PlayerDashCollision>();

        if (trashLayerMask == 0)
            trashLayerMask = LayerMask.GetMask("Trash");

        if (enemyLayerMask == 0)
            enemyLayerMask = LayerMask.GetMask("Enemy");

        //Debug.Log(
        //    $"[PlayerDash] Start snapshot | currentDamage={dashDamage} | baseDashDamage={baseDashDamage} | object={name}",
        //    this
        //);
    }

    void Update()
    {
        if (rb == null || movement == null)
            return;

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (!movement.enabled)
            return;

        if (IsDashPressed() && cooldownTimer <= 0f && !isDashing)
            StartDash();
    }

    void FixedUpdate()
    {
        if (!isDashing || rb == null) return;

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
        if (rb == null || movement == null)
            return;

        if (!movement.TryGetMouseWorldPosition(out Vector2 mouseWorld))
            return;

        ObjectiveManager.Instance?.ReportDash();

        hitObjectsThisDash.Clear();
        hitCrabsThisDash.Clear();
        damageablesHitThisDash.Clear();
        isDashing = true;
        dashTimer = dashDuration;
        cooldownTimer = dashCooldown;
        lastDashPosition = rb.position;

        dashDirection = (mouseWorld - (Vector2)transform.position).normalized;
        if (dashDirection.sqrMagnitude <= 0.0001f)
            dashDirection = transform.localScale.x >= 0f ? Vector2.right : Vector2.left;

        SoundManager.Instance?.PlaySFX(sfxDash);

        playerAnimator?.TriggerBite();
        SoundManager.Instance?.PlaySFX(sfxBite);
        playerHealth?.OnDash();

        movement.enabled = false;

        if (debugDashInput)
        {
            Debug.Log(
                $"[PlayerDash] Dash started | damage={dashDamage} | direction={dashDirection} | frame={Time.frameCount} | object={name}",
                this
            );
        }
    }

    void StopDash()
    {
        isDashing = false;
        rb.linearVelocity = Vector2.zero;
        if (playerHealth != null && playerHealth.IsDead) return;
        if (movement != null && CanRestoreMovement()) movement.enabled = true;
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
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (playerHealth != null && playerHealth.IsDead) return;
        if (movement != null && CanRestoreMovement()) movement.enabled = true;
    }

    private bool CanRestoreMovement()
    {
        if (playerStun != null && playerStun.IsStunned)
            return false;

        if (playerKnockback != null && playerKnockback.IsKnockedBack)
            return false;

        if (dashCollision != null && dashCollision.IsStunned)
            return false;

        return true;
    }

    public void ApplyAttackUpgrade(int upgradeLevel, int damagePerLevel)
    {
        EnsureValidAttackConfig();
        baseDashDamage = Mathf.Max(baseDashDamage, DefaultDashDamage);
        int previousDamage = dashDamage;
        dashDamage = baseDashDamage + Mathf.Max(0, upgradeLevel) * Mathf.Max(0, damagePerLevel);
        LogAttackChange("ApplyAttackUpgrade", previousDamage, dashDamage,
            $"base={baseDashDamage}, level={upgradeLevel}, perLevel={damagePerLevel}");
    }

    private bool IsDashPressed()
    {
        if (Mouse.current != null)
            return Mouse.current.rightButton.isPressed;

        return false;
    }

    private void EnsureValidAttackConfig()
    {
        if (dashDamage <= 0)
        {
            int previousDamage = dashDamage;
            dashDamage = DefaultDashDamage;
            Debug.LogWarning("[PlayerDash] dashDamage <= 0 terdeteksi. Nilai dipulihkan ke default 1. Cek nilai prefab Player.", this);
            LogAttackChange("EnsureValidAttackConfig", previousDamage, dashDamage, "auto-restore default");
        }

        if (baseDashDamage <= 0)
            baseDashDamage = dashDamage;
    }

    private void LogAttackChange(string source, int previousDamage, int newDamage, string details)
    {
        if (!debugAttackChanges)
            return;

        Debug.Log(
            $"[PlayerDash] Attack changed by {source} | {previousDamage} -> {newDamage} | {details} | frame={Time.frameCount} | object={name}",
            this
        );
    }
}
