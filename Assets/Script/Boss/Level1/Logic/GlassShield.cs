using UnityEngine;
using System.Collections;


public class GlassShield : MonoBehaviour
{
    // ──────────────────────────────────────────
    // Inspector
    // ──────────────────────────────────────────

    [Header("References")]
    [Tooltip("SpriteRenderer kaca pelindung (ada di GameObject ini atau child).")]
    [SerializeField] private SpriteRenderer shieldSprite;

    [Tooltip("Collider kaca pelindung. Saat terbuka, collider ini dimatikan.")]
    [SerializeField] private Collider2D shieldCollider;

    [Header("Animasi Terbuka")]
    [Tooltip("Tipe animasi saat shield terbuka.")]
    [SerializeField] private ShieldOpenMode openMode = ShieldOpenMode.SplitLeftRight;

    [Tooltip("Durasi animasi membuka (detik).")]
    [SerializeField] private float openDuration = 0.35f;

    [Tooltip("Durasi animasi menutup (detik).")]
    [SerializeField] private float closeDuration = 0.4f;

    [Tooltip("Seberapa jauh shield bergerak saat terbuka (unit lokal).")]
    [SerializeField] private float openDistance = 0.8f;

    [Header("Split — dua bagian kiri & kanan")]
    [Tooltip("Hanya dipakai jika openMode = SplitLeftRight. " +
             "Drag child kiri dan kanan shield ke sini.")]
    [SerializeField] private Transform shieldLeft;
    [SerializeField] private Transform shieldRight;

    [Header("Warna")]
    [Tooltip("Warna kaca saat tertutup (solid / semi-transparan).")]
    [SerializeField] private Color closedColor = new Color(0.4f, 0.8f, 1f, 0.8f);

    [Tooltip("Warna kaca saat terbuka (lebih transparan).")]
    [SerializeField] private Color openColor = new Color(0.4f, 0.8f, 1f, 0.2f);

    [Header("Audio")]
    [SerializeField] private AudioClip sfxOpen;
    [SerializeField] private AudioClip sfxClose;

    // ──────────────────────────────────────────
    // Private State
    // ──────────────────────────────────────────

    private bool isOpen = false;
    private Coroutine animCoroutine;

    // Posisi lokal awal masing-masing bagian (untuk animasi reset)
    private Vector3 leftClosedPos;
    private Vector3 rightClosedPos;
    private Vector3 singleClosedPos;
    private Quaternion singleClosedRot;

    // ──────────────────────────────────────────
    // Unity Lifecycle
    // ──────────────────────────────────────────

    private void Awake()
    {
        // Simpan posisi awal
        if (shieldLeft != null) leftClosedPos = shieldLeft.localPosition;
        if (shieldRight != null) rightClosedPos = shieldRight.localPosition;

        if (shieldSprite != null)
        {
            singleClosedPos = shieldSprite.transform.localPosition;
            singleClosedRot = shieldSprite.transform.localRotation;
        }

        // Pastikan shield tertutup di awal
        ApplyClosedState(instant: true);
    }

    // ──────────────────────────────────────────
    // Public API
    // ──────────────────────────────────────────

    /// <summary>
    /// Dipanggil dari BossAttackShockwave.
    ///   open = true  → shield terbuka (player bisa menghantam core)
    ///   open = false → shield menutup (core kembali terlindungi)
    /// </summary>
    public void SetShieldOpen(bool open)
    {
        if (open == isOpen) return;
        isOpen = open;

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(open ? OpenAnimation() : CloseAnimation());
    }

    /// <summary>Kembalikan ke keadaan awal tanpa animasi (misal saat boss mati).</summary>
    public void ForceClose()
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        isOpen = false;
        ApplyClosedState(instant: true);
    }

    // ──────────────────────────────────────────
    // Animasi
    // ──────────────────────────────────────────

    private IEnumerator OpenAnimation()
    {
        SoundManager.Instance?.PlaySFX(sfxOpen);

        // Nonaktifkan collider SEGERA saat mulai membuka
        if (shieldCollider != null)
            shieldCollider.enabled = false;

        switch (openMode)
        {
            case ShieldOpenMode.SplitLeftRight:
                yield return StartCoroutine(
                    AnimateSplit(opening: true, openDuration));
                break;

            case ShieldOpenMode.RotateOpen:
                yield return StartCoroutine(
                    AnimateRotate(opening: true, openDuration));
                break;

            case ShieldOpenMode.SlideUp:
                yield return StartCoroutine(
                    AnimateSlide(opening: true, openDuration, Vector3.up));
                break;
        }

        // Warnai menjadi transparan
        if (shieldSprite != null)
            shieldSprite.color = openColor;
    }

    private IEnumerator CloseAnimation()
    {
        SoundManager.Instance?.PlaySFX(sfxClose);

        // Warnai kembali solid selama menutup
        if (shieldSprite != null)
            shieldSprite.color = closedColor;

        switch (openMode)
        {
            case ShieldOpenMode.SplitLeftRight:
                yield return StartCoroutine(
                    AnimateSplit(opening: false, closeDuration));
                break;

            case ShieldOpenMode.RotateOpen:
                yield return StartCoroutine(
                    AnimateRotate(opening: false, closeDuration));
                break;

            case ShieldOpenMode.SlideUp:
                yield return StartCoroutine(
                    AnimateSlide(opening: false, closeDuration, Vector3.up));
                break;
        }

        // Aktifkan kembali collider setelah SELESAI menutup
        if (shieldCollider != null)
            shieldCollider.enabled = true;
    }

    // ── Mode Split (kiri & kanan berpisah) ──────────────────

    private IEnumerator AnimateSplit(bool opening, float duration)
    {
        if (shieldLeft == null || shieldRight == null) yield break;

        Vector3 leftTarget = opening
            ? leftClosedPos + Vector3.left * openDistance
            : leftClosedPos;

        Vector3 rightTarget = opening
            ? rightClosedPos + Vector3.right * openDistance
            : rightClosedPos;

        Vector3 leftStart = shieldLeft.localPosition;
        Vector3 rightStart = shieldRight.localPosition;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float e = opening
                ? EaseOutBack(t)   // memantul sedikit saat terbuka
                : EaseInCubic(t);  // cepat menutup

            shieldLeft.localPosition = Vector3.LerpUnclamped(leftStart, leftTarget, e);
            shieldRight.localPosition = Vector3.LerpUnclamped(rightStart, rightTarget, e);
            yield return null;
        }

        shieldLeft.localPosition = leftTarget;
        shieldRight.localPosition = rightTarget;
    }

    // ── Mode Rotate (berputar membuka seperti pintu) ─────────

    private IEnumerator AnimateRotate(bool opening, float duration)
    {
        if (shieldSprite == null) yield break;

        Quaternion startRot = shieldSprite.transform.localRotation;
        // Buka = putar 90° di sumbu Y (seperti pintu membuka)
        Quaternion targetRot = opening
            ? Quaternion.Euler(0f, 90f, 0f)
            : singleClosedRot;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float e = opening ? EaseOutBack(t) : EaseInCubic(t);

            shieldSprite.transform.localRotation =
                Quaternion.SlerpUnclamped(startRot, targetRot, e);
            yield return null;
        }

        shieldSprite.transform.localRotation = targetRot;
    }

    // ── Mode Slide (geser ke satu arah) ──────────────────────

    private IEnumerator AnimateSlide(bool opening, float duration, Vector3 direction)
    {
        if (shieldSprite == null) yield break;

        Vector3 start = shieldSprite.transform.localPosition;
        Vector3 target = opening
            ? singleClosedPos + direction * openDistance
            : singleClosedPos;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float e = opening ? EaseOutBack(t) : EaseInCubic(t);

            shieldSprite.transform.localPosition =
                Vector3.LerpUnclamped(start, target, e);
            yield return null;
        }

        shieldSprite.transform.localPosition = target;
    }

    // ──────────────────────────────────────────
    // Helpers
    // ──────────────────────────────────────────

    private void ApplyClosedState(bool instant)
    {
        if (shieldCollider != null)
            shieldCollider.enabled = true;

        if (shieldSprite != null)
            shieldSprite.color = closedColor;

        if (!instant) return;

        if (shieldLeft != null) shieldLeft.localPosition = leftClosedPos;
        if (shieldRight != null) shieldRight.localPosition = rightClosedPos;

        if (shieldSprite != null)
        {
            shieldSprite.transform.localPosition = singleClosedPos;
            shieldSprite.transform.localRotation = singleClosedRot;
        }
    }

    // Easing functions
    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    private static float EaseInCubic(float t) => t * t * t;

    // ──────────────────────────────────────────
    // Enum
    // ──────────────────────────────────────────

    public enum ShieldOpenMode
    {
        SplitLeftRight, // Kiri & kanan berpisah — perlu shieldLeft & shieldRight
        RotateOpen,     // Berputar 90° seperti pintu — perlu shieldSprite tunggal
        SlideUp         // Geser ke atas — perlu shieldSprite tunggal
    }
}
