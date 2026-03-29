using UnityEngine;

/// <summary>
/// ArchiveEntryData — ScriptableObject untuk satu entry di Archive.
/// Buat satu asset per jenis sampah atau musuh.
///
/// CARA BUAT:
///   Klik kanan di Project → Create → Game/Archive/Trash Entry
///                                atau Game/Archive/Enemy Entry
/// </summary>
[CreateAssetMenu(fileName = "ArchiveEntry",
                 menuName = "Game/Archive/Entry Enemy or Trash")]
public class ArchiveEntryData : ScriptableObject
{
    [Header("Identifikasi")]
    [Tooltip("Nama unik yang dipakai sebagai key di GameData.discoveredTrash / discoveredEnemies.\n" +
             "Harus sama persis dengan nama yang di-Report dari game.")]
    public string entryId;

    [Header("Tampilan")]
    public string displayName;
    public Sprite thumbnail;        // gambar object di grid dan panel detail

    [Header("Info Detail")]
    public int pointValue;
    [Tooltip("Varian jenis object. Contoh: 'Plastik', 'Logam', 'Organik'")]
    public string variant;
    [Tooltip("Level/lokasi tempat object ini bisa ditemukan.")]
    public string whereToFind;
    [TextArea(3, 6)]
    public string description;
}