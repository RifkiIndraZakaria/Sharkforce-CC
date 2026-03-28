/// <summary>
/// Konstanta indeks serangan bos Level 1.
/// Digunakan bersama oleh BossManager (ExecuteNextAttack switch-case)
/// dan BossAttackPlanner (ChooseNext return values) agar tidak ada
/// magic number yang tersebar di berbagai file.
/// </summary>
public static class BossAttackConstants
{
    /// <summary>Serangan Jangkar — BossAttackAnchor.ExecuteAttack()</summary>
    public const int ANCHOR    = 0;

    /// <summary>Serangan Roket — BossAttackRocket.ExecuteAttack()</summary>
    public const int ROCKET    = 1;

    /// <summary>Serangan Shockwave — BossAttackShockwave.ExecuteAttack()</summary>
    public const int SHOCKWAVE = 2;

    /// <summary>Serangan Bom — BossAttackBomb.ExecuteAttack() (mulai fase 2)</summary>
    public const int BOMB      = 3;
}
