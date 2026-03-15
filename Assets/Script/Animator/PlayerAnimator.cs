using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject normalRoot;   // GameObject "Normal"
    [SerializeField] private GameObject flipRoot;     // GameObject "Flip"
    [SerializeField] private SpriteRenderer eyeRenderer;
    [SerializeField] private Sprite eyeNormal;
    [SerializeField] private Sprite eyeFear;

    private PlayerFollowMouse movement;
    private bool isFacingRight = true;
    private bool isFlipping = false;

    private void Awake()
    {
        movement = GetComponent<PlayerFollowMouse>();
    }

    private void Update()
    {
        HandleMovementAnim();
        HandleFlip();
    }

    private void HandleMovementAnim()
    {
        bool moving = movement.GetCurrentVelocity().magnitude > 0.1f;
        animator.SetBool("isMoving", moving);
    }

    private void HandleFlip()
    {
        // Jangan proses flip baru kalau sedang animasi flip
        if (isFlipping) return;

        Vector2 vel = movement.GetCurrentVelocity();

        bool shouldFlipLeft = vel.x < -0.1f && isFacingRight;
        bool shouldFlipRight = vel.x > 0.1f && !isFacingRight;

        if (shouldFlipLeft || shouldFlipRight)
        {
            isFlipping = true;

            // Sembunyikan Normal, tampilkan Flip
            normalRoot.SetActive(false);
            flipRoot.SetActive(true);

            animator.SetTrigger("isFlipping");

            // Simpan arah tujuan untuk dipakai setelah flip selesai
            isFacingRight = !isFacingRight;
        }
    }

    // Dipanggil dari Animation Event di akhir clip Flip_Anim
    public void OnFlipFinished()
    {
        // Sembunyikan Flip, tampilkan Normal kembali
        flipRoot.SetActive(false);
        normalRoot.SetActive(true);

        // Mirror Normal sesuai arah baru
        float scaleX = isFacingRight ? 1f : -1f;
        normalRoot.transform.localScale = new Vector3(scaleX, 1f, 1f);

        isFlipping = false;
    }

    public void TriggerBite()
    {
        animator.SetTrigger("isBiting");
    }

    public void SetFearEyes(bool isFear)
    {
        eyeRenderer.sprite = isFear ? eyeFear : eyeNormal;
    }
}
