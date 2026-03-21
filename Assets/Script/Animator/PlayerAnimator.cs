using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject normalRoot;   // GameObject "Normal"
    [SerializeField] private GameObject flipRoot;     // GameObject "Flip"
    [SerializeField] private SpriteRenderer eyeRenderer;
    [SerializeField] private Sprite eyeNormal;
    [SerializeField] private Sprite eyeFear;

    [Header("Tilt")]
    [SerializeField] private float maxTiltAngle = 25f;  // maksimal kemiringan dalam derajat
    [SerializeField] private float tiltSpeed = 5f;       // kecepatan transisi tilt
    [SerializeField] private Transform normalTiltRoot;   // drag GameObject "Normal"
    [SerializeField] private Transform flipTiltRoot;     // drag GameObject "Flip"


    private PlayerFollowMouse movement;
    private bool isFacingRight = false;
    private bool isFlipping = false;
    private float currentTilt = 0f;

    private void Awake()
    {
        movement = GetComponent<PlayerFollowMouse>();
    }

    private void Start()
    {
        flipRoot.SetActive(false);
        normalRoot.SetActive(true);

        // Sprite asli hadap kiri → scaleX = 1 sudah benar (tidak perlu mirror)
        normalRoot.transform.localScale = new Vector3(1f, 1f, 1f);
    }

    private void Update()
    {
        HandleMovementAnim();
        HandleFlip();
        HandleTilt(); // tambahkan ini
    }

    private void HandleMovementAnim()
    {
        bool moving = movement.GetCurrentVelocity().magnitude > 0.1f;
        animator.SetBool("isMoving", moving);
    }

    private void HandleFlip()
    {
        if (isFlipping) return;

        Vector2 vel = movement.GetCurrentVelocity();

        bool shouldFlipRight = vel.x > 0.1f && !isFacingRight;
        bool shouldFlipLeft = vel.x < -0.1f && isFacingRight;

        if (shouldFlipRight || shouldFlipLeft)
        {
            isFlipping = true;
            animator.ResetTrigger("isFlipping");

            normalRoot.SetActive(false);
            flipRoot.SetActive(true);

            // Mirror flipRoot sesuai arah tujuan
            // Sprite asli hadap kiri:
            // tujuan kanan (shouldFlipRight) → perlu mirror → scaleX = -1
            // tujuan kiri  (shouldFlipLeft)  → tidak perlu  → scaleX =  1
            float flipScaleX = shouldFlipRight ? 1f : -1f;
            flipRoot.transform.localScale = new Vector3(flipScaleX, 1f, 1f);

            animator.SetTrigger("isFlipping");
            isFacingRight = !isFacingRight;
        }
    }

    // Dipanggil dari Animation Event di akhir clip Flip_Anim
    public void OnFlipFinished()
    {
        flipRoot.SetActive(false);
        normalRoot.SetActive(true);

        // Sprite asli hadap kiri:
        // isFacingRight = true  → perlu mirror  → scaleX = -1
        // isFacingRight = false → tidak perlu   → scaleX =  1
        float scaleX = isFacingRight ? -1f : 1f;
        normalRoot.transform.localScale = new Vector3(scaleX, 1f, 1f);

        isFlipping = false;
    }

    public void TriggerBite()
    {
        animator.SetTrigger("isBitting");
    }

    public void SetFearEyes(bool isFear)
    {
        eyeRenderer.sprite = isFear ? eyeFear : eyeNormal;
    }

    private void HandleTilt()
    {
        // Ambil posisi mouse di world space
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(
            Mouse.current.position.ReadValue()
        );

        // Hitung selisih Y antara mouse dan player
        float deltaY = mouseWorld.y - transform.position.y;

        // Normalisasi deltaY ke range -1 sampai 1
        // clampRange menentukan seberapa jauh jarak Y sebelum mencapai tilt maksimal
        float clampRange = 3f;
        float normalizedY = Mathf.Clamp(deltaY / clampRange, -1f, 1f);

        // Hitung target tilt
        // Mouse di atas → tilt positif (miring ke atas)
        // Mouse di bawah → tilt negatif (miring ke bawah)
        float targetTilt = -normalizedY * maxTiltAngle;

        // Flip kanan: tilt normal
        // Flip kiri (scale -1): tilt perlu dibalik supaya arah miringnya benar
        bool facingLeft = normalRoot.transform.localScale.x < 0f;
        if (facingLeft) targetTilt = -targetTilt;

        // Lerp untuk transisi halus
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSpeed);

        // Apply rotasi ke Normal dan Flip
        if (normalRoot.activeSelf)
            normalTiltRoot.localRotation = Quaternion.Euler(0f, 0f, currentTilt);

        if (flipRoot.activeSelf)
            flipTiltRoot.localRotation = Quaternion.Euler(0f, 0f, currentTilt);
    }

    public void StopAnimator()
    {
        animator.enabled = false;
    }
}
