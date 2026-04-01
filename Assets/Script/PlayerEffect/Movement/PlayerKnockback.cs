using UnityEngine;
using System.Collections;

public class PlayerKnockback : MonoBehaviour
{
    private PlayerFollowMouse movement;
    private PlayerHealth playerHealth;
    private PlayerDash dash;
    private Rigidbody2D rb;
    private PlayerStun playerStun; // Referensi ke script stun
    private PlayerReferenceBinder referenceBinder;

    public bool IsKnockedBack { get; private set; }

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        movement = referenceBinder != null ? referenceBinder.PlayerFollowMouse : GetComponent<PlayerFollowMouse>();
        playerHealth = referenceBinder != null ? referenceBinder.PlayerHealth : GetComponent<PlayerHealth>();
        dash = referenceBinder != null ? referenceBinder.PlayerDash : GetComponent<PlayerDash>();
        rb = referenceBinder != null ? referenceBinder.PlayerRigidbody : GetComponent<Rigidbody2D>();
        playerStun = GetComponent<PlayerStun>();
    }

    /// <param name="direction">Arah pantulan (harus di-normalize)</param>
    /// <param name="force">Kekuatan pantulan</param>
    /// <param name="duration">Berapa lama player kehilangan kontrol (melayang)</param>
    public void ApplyKnockback(Vector2 direction, float force, float duration)
    {
        if (IsKnockedBack) return;
        StartCoroutine(KnockbackRoutine(direction, force, duration));
    }

    private IEnumerator KnockbackRoutine(Vector2 direction, float force, float duration)
    {
        if (rb == null)
            yield break;

        IsKnockedBack = true;

        // 1. Hentikan dash jika sedang dash (karena nabrak core)
        if (dash != null && dash.IsDashing) dash.ForceStopDash();

        // 2. Matikan pergerakan mouse agar gravitasi/force bisa bekerja murni
        if (movement != null) movement.enabled = false;

        // 3. Tembakkan player ke arah pantulan
        rb.linearVelocity = direction.normalized * force;

        // Tunggu player selesai melayang mundur
        yield return new WaitForSeconds(duration);

        // 4. Kembalikan kontrol HANYA JIKA player tidak sedang di-stun
        // (Mencegah bug dimana knockback selesai lebih dulu lalu membatalkan efek stun)
        if (playerStun == null || !playerStun.IsStunned)
        {
            if (BossCinematic.Instance != null && BossCinematic.Instance.IsPlayingCinematic)
            {
                IsKnockedBack = false;
                yield break;
            }

            if (playerHealth != null && playerHealth.IsDead) yield break;
            if (movement != null) movement.enabled = true;
        }

        IsKnockedBack = false;
    }
}
