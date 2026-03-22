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

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerFollowMouse>();
        waterSplash = GetComponent<PlayerWaterSplash>(); // tambahkan ini
    }

    public void EnterWater()
    {
        TutorialManager.Instance?.ReportEnterWater();

        IsInWater = true;
        rb.gravityScale = waterGravity;
        rb.linearDamping = waterDrag;
        movement.isInWater = true;

        // Spawn efek di posisi player saat menyentuh air
        waterSplash?.OnEnterWater(transform.position); // tambahkan ini
    }

    public void ExitWater()
    {
        IsInWater = false;
        rb.gravityScale = normalGravity;
        rb.linearDamping = normalDrag;
        movement.isInWater = false;
    }
}