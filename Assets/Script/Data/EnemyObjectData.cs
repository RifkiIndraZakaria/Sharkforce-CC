using UnityEngine;

[CreateAssetMenu(fileName = "EnemyObjectData",
                 menuName = "Game/Object Data/Enemy")]
public class EnemyObjectData : ScriptableObject
{
    [Header("Identitas & Archive")]
    [Tooltip("ID ini harus sama persis dengan yang ada di ArchiveDatabase")]
    public string enemyID;
    public string enemyName;
    public int scoreValue = 50;

    [Header("Status Dasar")]
    public float maxHealth = 100f;
    public float baseDamage = 20f;

    [Header("Efek Partikel")]
    public GameObject hitParticlePrefab;
    public GameObject deathParticlePrefab;

    [Header("Audio")]
    public AudioClip hitSound;
    public AudioClip deathSound;
}