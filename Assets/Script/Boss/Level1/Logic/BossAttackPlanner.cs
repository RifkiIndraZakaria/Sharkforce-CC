/// <summary>
/// Merencanakan urutan serangan bos berdasarkan fase saat ini.
/// Kelas ini adalah plain C# (bukan MonoBehaviour) sehingga mudah
/// diuji dan tidak memerlukan pengaturan tambahan di Inspector.
/// </summary>
public class BossAttackPlanner
{
    // Indeks serangan terakhir yang dipilih (dipakai untuk rotasi di fase 1)
    private int lastAttackIndex = -1;

    // Total serangan di fase 1 (anchor, rocket, shockwave — tanpa bom)
    private const int PHASE1_ATTACK_COUNT = 3;

    /// <summary>
    /// Pilih serangan berikutnya berdasarkan fase bos.
    /// State lastAttackIndex diperbarui secara internal.
    /// </summary>
    /// <param name="phase">Fase bos saat ini (1, 2, atau 3)</param>
    /// <returns>Indeks serangan yang dipilih</returns>
    public int ChooseNext(int phase)
    {
        int chosen = PickAttack(phase);
        lastAttackIndex = chosen;
        return chosen;
    }
    public void Reset()
    {
        lastAttackIndex = -1;
    }

    private int PickAttack(int phase)
    {
        switch (phase)
        {
            case 1:
                return (lastAttackIndex + 1) % PHASE1_ATTACK_COUNT;

            case 2:
                return PickPhase2();

            case 3:
                return PickPhase3();

            default:
                return BossAttackConstants.ANCHOR;
        }
    }

    private int PickPhase2()
    {
        int[] available = { BossAttackConstants.ANCHOR, BossAttackConstants.ROCKET,
            BossAttackConstants.SHOCKWAVE, BossAttackConstants.BOMB };
        return available[UnityEngine.Random.Range(0, available.Length)];
    }

    private int PickPhase3()
    {
        float roll = UnityEngine.Random.value;

        if (roll < 0.35f)      return BossAttackConstants.ROCKET;
        else if (roll < 0.65f) return BossAttackConstants.BOMB;
        else                   return BossAttackConstants.SHOCKWAVE;
    }
}
