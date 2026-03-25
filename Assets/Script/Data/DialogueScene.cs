using UnityEngine;

[CreateAssetMenu(fileName = "DialogueScene", menuName = "Dialogue/Dialogue Scene")]
public class DialogueScene : ScriptableObject
{
    [Header("Lokasi")]
    public string locationName;
    public Sprite background;

    [Header("Tampilan")]
    public bool useTransparentBackground = false; // true = transparan

    [Header("Karakter — bisa lebih dari satu per sisi")]
    public CharacterData[] leftCharacters;  // semua karakter yang mungkin muncul di kiri
    public CharacterData[] rightCharacters; // semua karakter yang mungkin muncul di kanan

    [Header("Musik")]
    public AudioClip musicClip;
    public bool forceRestartMusic;

    [Header("Dialog")]
    public DialogueLine[] lines;

    [Header("Transisi")]
    public string transitionText;    // teks besar saat transisi
    public string subTransitionText; // teks kecil saat transisi

    [Header("Setelah selesai")]
    public string nextSceneName;
    public DialogueScene nextDialogueScene;
}
