using UnityEngine;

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
    private PlayerReferenceBinder referenceBinder;
    private PauseMenuUI pauseMenu;
    private bool isFacingRight = false;
    private bool isFlipping = false;
    private float currentTilt = 0f;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        ResolveReferences();
    }

    private void Start()
    {
        if (flipRoot != null)
            flipRoot.SetActive(false);

        if (normalRoot != null)
        {
            normalRoot.SetActive(true);
            normalRoot.transform.localScale = new Vector3(1f, 1f, 1f);
        }
    }

    private void Update()
    {
        if (animator == null || movement == null)
        {
            ResolveReferences();
            if (animator == null || movement == null)
                return;
        }

        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            animator.SetBool("isMoving", false);
            return;
        }

        if (pauseMenu != null && pauseMenu.IsPaused)
        {
            animator.SetBool("isMoving", false);
            return;
        }

        if (!movement.enabled)
        {
            animator.SetBool("isMoving", false);
            return;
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
        if (isFlipping || normalRoot == null || flipRoot == null) return;
        if (!movement.TryGetMouseWorldPosition(out Vector2 mouseWorld)) return;

        float deltaX = mouseWorld.x - transform.position.x;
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

        float flipScaleX = shouldFlipRight ? 1f : -1f;
        flipRoot.transform.localScale = new Vector3(flipScaleX, 1f, 1f);

        animator.SetTrigger("isFlipping");
        isFacingRight = !isFacingRight;
    }

    public void OnFlipFinished()
    {
        if (flipRoot == null || normalRoot == null) return;

        flipRoot.SetActive(false);
        normalRoot.SetActive(true);

        float scaleX = isFacingRight ? -1f : 1f;
        normalRoot.transform.localScale = new Vector3(scaleX, 1f, 1f);

        isFlipping = false;
    }

    public void TriggerBite()
    {
        animator?.SetTrigger("isBitting");
    }

    public void SetFearEyes(bool isFear)
    {
        if (eyeRenderer != null)
            eyeRenderer.sprite = isFear ? eyeFear : eyeNormal;
    }

    private void HandleTilt()
    {
        if (normalRoot == null || normalTiltRoot == null || flipTiltRoot == null)
            return;

        if (!movement.TryGetMouseWorldPosition(out Vector2 mouseWorld))
            return;

        float deltaY = mouseWorld.y - transform.position.y;
        float clampRange = 3f;
        float normalizedY = Mathf.Clamp(deltaY / clampRange, -1f, 1f);
        float targetTilt = -normalizedY * maxTiltAngle;

        bool facingLeft = normalRoot.transform.localScale.x < 0f;
        if (facingLeft) targetTilt = -targetTilt;

        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSpeed);

        if (normalRoot.activeSelf)
            normalTiltRoot.localRotation = Quaternion.Euler(0f, 0f, currentTilt);

        if (flipRoot.activeSelf)
            flipTiltRoot.localRotation = Quaternion.Euler(0f, 0f, currentTilt);
    }

    public void StopAnimator()
    {
        if (animator != null)
            animator.enabled = false;
    }

    private void ResolveReferences()
    {
        if (referenceBinder == null)
            referenceBinder = GetComponent<PlayerReferenceBinder>();

        if (pauseMenu == null)
            pauseMenu = FindAnyObjectByType<PauseMenuUI>();

        if (movement == null)
            movement = referenceBinder != null
                ? referenceBinder.PlayerFollowMouse
                : GetComponent<PlayerFollowMouse>();

        if (animator == null)
            animator = GetComponent<Animator>();

        normalRoot = ResolveChildObject(normalRoot, "NormalRoot");
        flipRoot = ResolveChildObject(flipRoot, "FlipRoot");
        normalTiltRoot = ResolveChildTransform(normalTiltRoot, "NormalTiltRoot");
        flipTiltRoot = ResolveChildTransform(flipTiltRoot, "FlipTiltRoot");

        if (eyeRenderer == null)
        {
            Transform eyeTransform = FindChildByName("Eye");
            if (eyeTransform != null)
                eyeRenderer = eyeTransform.GetComponent<SpriteRenderer>();
        }
    }

    private GameObject ResolveChildObject(GameObject current, string name)
    {
        if (current != null) return current;
        Transform child = FindChildByName(name);
        return child != null ? child.gameObject : null;
    }

    private Transform ResolveChildTransform(Transform current, string name)
    {
        if (current != null) return current;
        return FindChildByName(name);
    }

    private Transform FindChildByName(string childName)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName)
                return child;
        }

        return null;
    }
}
