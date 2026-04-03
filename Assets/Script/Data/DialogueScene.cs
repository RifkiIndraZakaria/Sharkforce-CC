using UnityEngine;
using UnityEngine.Video;

[CreateAssetMenu(fileName = "DialogueScene",
                 menuName = "Dialogue/Dialogue Scene")]
public class DialogueScene : ScriptableObject
{
    [Header("Lokasi")]
    public string locationName;
    public Sprite background;

    [Header("Tampilan")]
    public bool useTransparentBackground = false;

    [Header("Karakter — bisa lebih dari satu per sisi")]
    public CharacterData[] leftCharacters;
    public CharacterData[] rightCharacters;

    [Header("Musik")]
    public AudioClip musicClip;
    public bool forceRestartMusic;

    // ── BARU: Cutscene sebelum dialog ─────────────────────────────
    [Header("Cutscene sebelum dialog (opsional)")]
    [Tooltip("Video yang diputar SEBELUM dialog ini dimulai. " +
             "Kosongkan jika tidak ada.")]
    public VideoClip introCutscene;

    [Header("Dialog")]
    public DialogueLine[] lines;

    // ── BARU: Cutscene setelah dialog ─────────────────────────────
    [Header("Cutscene setelah dialog (opsional)")]
    [Tooltip("Video yang diputar SETELAH dialog ini selesai, " +
             "sebelum pindah ke scene/dialog berikutnya. " +
             "Kosongkan jika tidak ada.")]
    public VideoClip outroCutscene;

    [Header("Transisi")]
    public string transitionText;
    public string subTransitionText;

    [Header("Setelah selesai")]
    public string nextSceneName;
    public DialogueScene nextDialogueScene;

    [Tooltip("Isi dengan LevelData jika setelah dialog ini langsung masuk ke gameplay level tertentu.")]
    public LevelData nextLevel;
}