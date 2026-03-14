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

    private Rigidbody2D rb;
    private PlayerFollowMouse movement;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerFollowMouse>();
    }

    public void EnterWater()
    {
        rb.gravityScale = waterGravity;
        rb.linearDamping = waterDrag;
        movement.isInWater = true;
    }

    public void ExitWater()
    {
        rb.gravityScale = normalGravity;
        rb.linearDamping = normalDrag;
        movement.isInWater = false;
    }
}
