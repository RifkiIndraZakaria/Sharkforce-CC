using UnityEngine;
using UnityEngine.Events;

public class BossHealth : MonoBehaviour
{
    [Header("HP")]
    [SerializeField] private float maxHP = 300f;
    [SerializeField] private float currentHP;

    [Header("Fase threshold")]
    [SerializeField] private float phase2At = 0.6f; // 60%
    [SerializeField] private float phase3At = 0.3f; // 30%

    [Header("Events")]
    public UnityEvent onPhase2;
    public UnityEvent onPhase3;
    public UnityEvent onDeath;
    public UnityEvent<float> onHealthChanged;  // 0-1

    public float HPPercent => currentHP / maxHP;
    public bool IsDead => currentHP <= 0f;
    public int Phase { get; private set; } = 1;

    private void Start()
    {
        currentHP = maxHP;
        onHealthChanged?.Invoke(HPPercent);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        currentHP = Mathf.Clamp(currentHP - amount, 0f, maxHP);
        onHealthChanged?.Invoke(HPPercent);

        CheckPhase();

        if (currentHP <= 0f)
            onDeath?.Invoke();
    }

    private void CheckPhase()
    {
        // Pastikan tidak trigger phase yang sama dua kali
        if (Phase == 1 && HPPercent <= phase2At)
        {
            Phase = 2;
            Debug.Log($"Phase 2 triggered! HP: {currentHP}/{maxHP}");
            onPhase2?.Invoke();
        }
        else if (Phase == 2 && HPPercent <= phase3At)
        {
            Phase = 3;
            Debug.Log($"Phase 3 triggered! HP: {currentHP}/{maxHP}");
            onPhase3?.Invoke();
        }
    }
}