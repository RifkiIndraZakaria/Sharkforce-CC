using UnityEngine;
using System.Collections;

public class PlayerKnockback : MonoBehaviour
{
    private PlayerFollowMouse movement;
    private PlayerHealth playerHealth;
    private PlayerDash dash;
    private Rigidbody2D rb;
    private PlayerStun playerStun; // Referensi ke script stun

    public bool IsKnockedBack { get; private set; }

    private void Awake()
    {
        movement = GetComponent<PlayerFollowMouse>();
        playerHealth = GetComponent<PlayerHealth>();
        dash = GetComponent<PlayerDash>();
        rb = GetComponent<Rigidbody2D>();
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
            if (playerHealth != null && playerHealth.IsDead) yield break;
            if (movement != null) movement.enabled = true;
        }

        IsKnockedBack = false;
    }
}