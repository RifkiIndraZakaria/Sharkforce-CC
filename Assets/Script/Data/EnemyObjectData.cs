using UnityEngine;

/// <summary>
/// EnemyObjectData — ScriptableObject yang menyimpan data musuh.
/// Dipakai oleh dua sistem sekaligus:
///
///   1. GAMEPLAY  → CrabEnemy, BossHealth, dll membaca field
///                  seperti maxHealth, damage, dsb.
///
///   2. ARCHIVE   → ArchiveUI membaca field display seperti
///                  displayName, thumbnail, description, dsb.
///
/// CARA BUAT:
///   Klik kanan di Project
///   → Create → Game/Enemy/Enemy Data
///
/// CARA PAKAI DI MUSUH:
///   Tambahkan field [SerializeField] private EnemyObjectData data;
///   di CrabEnemy atau BossHealth, lalu drag asset ke Inspector.
///   Panggil GameManager.Instance.Data.DiscoverEnemy(data.enemyId)
///   atau DefeatEnemy(data.enemyId) pada saat yang tepat.
/// </summary>
[CreateAssetMenu(fileName = "EnemyData",
                 menuName = "Game/Enemy/Enemy")]
public class EnemyObjectData : ScriptableObject
{
    // ══════════════════════════════════════════
    // IDENTIFIKASI
    // ══════════════════════════════════════════

    [Header("Identifikasi")]
    [Tooltip("ID unik musuh.\n" +
             "Harus sama persis dengan string yang di-pass ke\n" +
             "GameData.DiscoverEnemy() dan GameData.DefeatEnemy().\n\n" +
             "Contoh: 'crab_enemy', 'boss_ship'")]
    public string enemyId;

    // ══════════════════════════════════════════
    // TAMPILAN ARCHIVE
    // ══════════════════════════════════════════

    //[Header("Tampilan Archive")]
    //public string displayName;

    //[Tooltip("Gambar musuh yang tampil di grid dan panel detail archive.")]
    //public Sprite thumbnail;

    //[Tooltip("Tipe/kategori musuh. Contoh: 'Krustasea', 'Mekanik', 'Boss'")]
    //public string enemyType;

    //[Tooltip("Level atau area tempat musuh ini bisa ditemui.")]
    //public string whereToFind;

    //[TextArea(3, 6)]
    //[Tooltip("Deskripsi lore musuh yang ditampilkan di archive.")]
    //public string description;

    // ══════════════════════════════════════════
    // GAMEPLAY — Stats
    // ══════════════════════════════════════════

    [Header("Stats")]
    public int maxHealth = 1;

    [Tooltip("Poin yang diberikan saat musuh dikalahkan.")]
    public int scoreValue = 50;

    // ══════════════════════════════════════════
    // GAMEPLAY — Combat
    // ══════════════════════════════════════════

    [Header("Combat")]
    public float damageToPlayer = 15f;
    public float knockbackForce = 8f;
    public float knockbackDuration = 0.4f;

    // ══════════════════════════════════════════
    // GAMEPLAY — Audio
    // ══════════════════════════════════════════

    [Header("Audio")]
    public AudioClip sfxHit;
    public AudioClip sfxDeath;

    // ══════════════════════════════════════════
    // GAMEPLAY — Partikel
    // ══════════════════════════════════════════

    [Header("Partikel")]
    public GameObject hitParticlePrefab;
    public GameObject deathParticlePrefab;
}