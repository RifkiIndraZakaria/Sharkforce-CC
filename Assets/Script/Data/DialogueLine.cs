using UnityEngine;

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

    public AudioClip clueSound;

    public enum CharacterSide { Left, Right }
}