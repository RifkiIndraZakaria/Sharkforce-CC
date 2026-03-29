using UnityEngine;

/// <summary>
/// ArchiveDatabase — Satu ScriptableObject yang menyimpan
/// semua daftar entry Trash dan Enemy.
///
/// CARA BUAT:
///   Klik kanan di Project → Create → Game/Archive/Archive Database
///   Lalu drag semua ArchiveEntryData ke array yang sesuai.
/// </summary>
[CreateAssetMenu(fileName = "ArchiveDatabase",
                 menuName = "Game/Archive/Archive Database")]
public class ArchiveDatabase : ScriptableObject
{
    [Header("Daftar Sampah (urutan = urutan di grid)")]
    public ArchiveEntryData[] trashEntries;

    [Header("Daftar Musuh")]
    public ArchiveEntryData[] enemyEntries;
}