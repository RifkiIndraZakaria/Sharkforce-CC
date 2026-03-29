using UnityEngine;

[CreateAssetMenu(fileName = "TrashObjectData",
                 menuName = "Game/Object Data/Boss")]
public class BossData : EnemyObjectData // <-- Perhatikan ini inherit dari EnemyData
{
    [Header("Fase Pertarungan")]
    [Tooltip("Persentase HP untuk masuk ke Fase 2 (0.0 - 1.0)")]
    public float phase2At = 0.6f;

    [Tooltip("Persentase HP untuk masuk ke Fase 3 (0.0 - 1.0)")]
    public float phase3At = 0.3f;
}