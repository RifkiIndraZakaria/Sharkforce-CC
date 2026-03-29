using UnityEngine;
using UnityEngine.Events;

public class BossHealth : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private BossData bossData;

    [Header("Events")]
    public UnityEvent onPhase2;
    public UnityEvent onPhase3;
    public UnityEvent onDeath;
    public UnityEvent<float> onHealthChanged;  // 0-1

    private float currentHP;

    public float HPPercent => currentHP / bossData.maxHealth;
    public bool IsDead => currentHP <= 0f;
    public int Phase { get; private set; } = 1;

    private void Start()
    {
        // Ambil max HP dari ScriptableObject
        currentHP = bossData.maxHealth;
        onHealthChanged?.Invoke(HPPercent);

        // Daftarkan boss ini di Archive karena player sudah melihatnya
        GameManager.Instance?.Data.DiscoverEnemy(bossData.enemyID);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        currentHP = Mathf.Clamp(currentHP - amount, 0f, bossData.maxHealth);
        onHealthChanged?.Invoke(HPPercent);

        CheckPhase();

        if (currentHP <= 0f)
            onDeath?.Invoke();
    }

    private void CheckPhase()
    {
        // Ambil batas fase dari ScriptableObject
        if (Phase == 1 && HPPercent <= bossData.phase2At)
        {
            Phase = 2;
            onPhase2?.Invoke();
        }
        else if (Phase == 2 && HPPercent <= bossData.phase3At)
        {
            Phase = 3;
            onPhase3?.Invoke();
        }
    }
}