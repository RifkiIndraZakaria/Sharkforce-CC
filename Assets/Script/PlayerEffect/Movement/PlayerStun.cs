using UnityEngine;
using System.Collections;

public class PlayerStun : MonoBehaviour
{
    [Header("Visual Efek (Opsional)")]
    [SerializeField] private GameObject stunEffectPrefab; // Misal: ikon bintang di atas kepala

    private PlayerFollowMouse movement;
    private PlayerHealth playerHealth;
    private PlayerDash dash;
    private Rigidbody2D rb;
    private GameObject activeStunEffect;
    private PlayerReferenceBinder referenceBinder;

    public bool IsStunned { get; private set; }

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        movement = referenceBinder != null ? referenceBinder.PlayerFollowMouse : GetComponent<PlayerFollowMouse>();
        playerHealth = referenceBinder != null ? referenceBinder.PlayerHealth : GetComponent<PlayerHealth>();
        dash = referenceBinder != null ? referenceBinder.PlayerDash : GetComponent<PlayerDash>();
        rb = referenceBinder != null ? referenceBinder.PlayerRigidbody : GetComponent<Rigidbody2D>();
    }

    public void ApplyStun(float duration)
    {
        // Jika sudah stun, reset durasinya (opsional, di sini kita biarkan saja)
        if (IsStunned) return;

        StartCoroutine(StunRoutine(duration));
    }

    private IEnumerator StunRoutine(float duration)
    {
        if (rb == null)
            yield break;

        IsStunned = true;

        // 1. Hentikan aksi yang sedang berjalan
        if (dash != null && dash.IsDashing) dash.ForceStopDash();

        // 2. Matikan kontrol player
        if (movement != null) movement.enabled = false;
        if (dash != null) dash.enabled = false;

        // 3. Hentikan momentum fisik
        rb.linearVelocity = Vector2.zero;

        // 4. Munculkan efek visual jika ada
        if (stunEffectPrefab != null)
        {
            activeStunEffect = Instantiate(stunEffectPrefab, transform.position + Vector3.up, Quaternion.identity, transform);
        }

        // Tunggu sampai durasi stun habis
        yield return new WaitForSeconds(duration);


        // 5. Bersihkan efek dan kembalikan kontrol
        if (activeStunEffect != null) Destroy(activeStunEffect);

        if (BossCinematic.Instance != null && BossCinematic.Instance.IsPlayingCinematic)
        {
            IsStunned = false;
            yield break;
        }

        if (playerHealth != null && playerHealth.IsDead) yield break;
        if (movement != null) movement.enabled = true;
        if (dash != null) dash.enabled = true;

        IsStunned = false;
    }
}
