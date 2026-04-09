using UnityEngine;
using System.Collections;

public class PlayerWaterPhysics : MonoBehaviour
{
    [Header("Normal (udara)")]
    [SerializeField] private float normalGravity = 3f;
    [SerializeField] private float normalDrag = 0f;

    [Header("Di dalam air")]
    [SerializeField] private float waterGravity = 0.5f;
    [SerializeField] private float waterDrag = 3f;

    public bool IsInWater { get; private set; }

    private Rigidbody2D rb;
    private PlayerFollowMouse movement;
    private PlayerWaterSplash waterSplash; // tambahkan ini
    private PlayerReferenceBinder referenceBinder;
    private Collider2D[] playerColliders;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        rb = referenceBinder != null ? referenceBinder.PlayerRigidbody : GetComponent<Rigidbody2D>();
        movement = referenceBinder != null ? referenceBinder.PlayerFollowMouse : GetComponent<PlayerFollowMouse>();
        waterSplash = GetComponent<PlayerWaterSplash>(); // tambahkan ini
        playerColliders = GetComponentsInChildren<Collider2D>(true);
    }

    private void OnEnable()
    {
        SyncInitialWaterState();
    }

    public void EnterWater(bool playSplash = true)
    {
        ObjectiveManager.Instance?.ReportEnterWater();

        IsInWater = true;
        if (rb != null)
        {
            rb.gravityScale = waterGravity;
            rb.linearDamping = waterDrag;
        }

        if (movement != null)
            movement.isInWater = true;

        // Spawn efek di posisi player saat menyentuh air
        if (playSplash)
            waterSplash?.OnEnterWater(transform.position); // tambahkan ini
    }

    public void ExitWater()
    {
        IsInWater = false;
        if (rb != null)
        {
            rb.gravityScale = normalGravity;
            rb.linearDamping = normalDrag;
        }

        if (movement != null)
            movement.isInWater = false;
    }

    private void SyncInitialWaterState()
    {
        if (playerColliders == null || playerColliders.Length == 0)
            playerColliders = GetComponentsInChildren<Collider2D>(true);

        bool overlapsWater = false;
        foreach (var playerCollider in playerColliders)
        {
            if (playerCollider == null)
                continue;

            Collider2D[] overlaps = Physics2D.OverlapBoxAll(
                playerCollider.bounds.center,
                playerCollider.bounds.size,
                0f);

            foreach (var overlap in overlaps)
            {
                if (overlap == null || overlap.transform.IsChildOf(transform))
                    continue;

                if (overlap.CompareTag("Water"))
                {
                    overlapsWater = true;
                    break;
                }
            }

            if (overlapsWater)
                break;
        }

        if (overlapsWater)
            EnterWater(playSplash: false);
        else
            ExitWater();
    }
}
