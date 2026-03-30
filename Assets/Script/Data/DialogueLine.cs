using UnityEngine;
using UnityEngine.Video;

[System.Serializable]
public class DialogueLine
{
    public CharacterData character;
    [TextArea(2, 5)]
    public string text;
    public int expressionIndex;
    public CharacterSide speakerSide;
    public float autoDelay = 2f;

    [Header("Karakter yang tampil per sisi")]
    public int leftCharacterIndex;
    public int rightCharacterIndex;

    [Header("Clue Image — kosongkan jika tidak ada")]
    public Sprite clueImage;        // gambar yang ditampilkan
    public string clueCaption;      // keterangan gambar (opsional)
    public bool waitForClose;     // true = dialog tunggu sampai gambar ditutup

    [Header("Audio & Music")] // Tambahkan header ini agar rapi
    public AudioClip clueSound;

    [Tooltip("Isi ini jika ingin MENGGANTI musik (BGM) saat baris dialog ini muncul. Kosongkan jika musik tetap sama.")]
    public AudioClip overrideMusic;

    [Header("Video Cutscene (Opsional)")]
    [Tooltip("Video ini akan diputar SEBELUM teks baris ini muncul.")]
    public VideoClip midCutscene;

    public enum CharacterSide { Left, Right }
}