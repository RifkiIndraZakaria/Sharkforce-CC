using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject normalRoot;
    [SerializeField] private GameObject flipRoot;
    [SerializeField] private SpriteRenderer eyeRenderer;
    [SerializeField] private Sprite eyeNormal;
    [SerializeField] private Sprite eyeFear;

    [Header("Tilt")]
    [SerializeField] private float maxTiltAngle = 25f;
    [SerializeField] private float tiltSpeed = 5f;
    [SerializeField] private Transform normalTiltRoot;
    [SerializeField] private Transform flipTiltRoot;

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
        normalRoot.transform.localScale = new Vector3(1f, 1f, 1f);
    }

    private void Update()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            animator.SetBool("isMoving", false); // Paksa animasi berenang berhenti
            return; // Abaikan kode di bawahnya agar hiu tidak flip atau tilt
        }

        HandleMovementAnim();
        HandleFlip();
        HandleTilt();
    }

    private void HandleMovementAnim()
    {
        bool moving = movement.GetCurrentVelocity().magnitude > 0.1f;
        animator.SetBool("isMoving", moving);
    }

    private void HandleFlip()
    {
        if (isFlipping) return;

        // ── FIX: Gunakan posisi mouse sebagai sumber kebenaran ─────
        //
        // SEBELUM: flip berdasarkan velocity.x
        //   → Masalah 1: velocity = 0 saat mouse di deadzone
        //     → sprite tidak flip walaupun mouse sudah di sisi lain
        //   → Masalah 2: saat dash, velocity baru berubah SETELAH
        //     movement.enabled = false, sehingga flip terlambat
        //
        // SESUDAH: flip berdasarkan posisi mouse relatif ke player
        //   → Mouse di kiri player  → player hadap kiri
        //   → Mouse di kanan player → player hadap kanan
        //   → Berlaku SELALU, termasuk saat deadzone dan saat dash
        // ──────────────────────────────────────────────────────────

        Vector2 mouseWorld = movement.GetMouseWorldPosition();
        float deltaX = mouseWorld.x - transform.position.x;

        // Threshold kecil agar tidak flip-flop saat mouse tepat
        // di atas player (deltaX ≈ 0).
        // Nilai 0.05f cukup untuk menghindari flicker.
        const float flipThreshold = 0.05f;

        bool mouseIsRight = deltaX > flipThreshold;
        bool mouseIsLeft = deltaX < -flipThreshold;

        bool shouldFlipRight = mouseIsRight && !isFacingRight;
        bool shouldFlipLeft = mouseIsLeft && isFacingRight;

        if (!shouldFlipRight && !shouldFlipLeft) return;

        isFlipping = true;
        animator.ResetTrigger("isFlipping");

        normalRoot.SetActive(false);
        flipRoot.SetActive(true);

        // Sprite asli hadap kiri:
        // tujuan kanan (shouldFlipRight) → mirror → scaleX = 1
        // tujuan kiri  (shouldFlipLeft)  → tidak  → scaleX = -1
        float flipScaleX = shouldFlipRight ? 1f : -1f;
        flipRoot.transform.localScale = new Vector3(flipScaleX, 1f, 1f);

        animator.SetTrigger("isFlipping");
        isFacingRight = !isFacingRight;
    }

    // Dipanggil dari Animation Event di akhir clip Flip_Anim
    public void OnFlipFinished()
    {
        flipRoot.SetActive(false);
        normalRoot.SetActive(true);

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
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(
            Mouse.current.position.ReadValue());

        float deltaY = mouseWorld.y - transform.position.y;
        float clampRange = 3f;
        float normalizedY = Mathf.Clamp(deltaY / clampRange, -1f, 1f);
        float targetTilt = -normalizedY * maxTiltAngle;

        bool facingLeft = normalRoot.transform.localScale.x < 0f;
        if (facingLeft) targetTilt = -targetTilt;

        currentTilt = Mathf.Lerp(currentTilt, targetTilt,
                      Time.deltaTime * tiltSpeed);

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