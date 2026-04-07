using UnityEngine;

[CreateAssetMenu(fileName = "ArchiveEntry",
                 menuName = "Game/Archive/Entry Enemy or Trash")]
public class ArchiveEntryData : ScriptableObject
{
    [Header("Identifikasi")]
    public string entryId;

    [Header("Tampilan")]
    public string displayName;
    public Sprite thumbnail;

    [Header("Info Detail")]
    public int pointValue;
    public string variant;
    public string whereToFind;

    [Tooltip("Isi dengan angka HP, misal: '5' atau '100'")]
    public string hpValue = "-";

    [Tooltip("Isi dengan efek/kemampuan, misal: 'Meledak' atau 'Menembak Laser'")]
    public string abilityDescription = "-";

    [Header("Audio (Opsional)")]
    [Tooltip("Suara khusus yang akan dimainkan saat objek ini diklik di Archive")]
    public AudioClip customSelectSound;

    [TextArea(3, 6)]
    public string description;

}