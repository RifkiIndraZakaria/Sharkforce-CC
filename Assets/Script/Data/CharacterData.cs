using UnityEngine;

[CreateAssetMenu(fileName = "CharacterData", menuName = "Dialogue/Character Data")]
public class CharacterData : ScriptableObject
{
    public string characterName;
    public Color nameColor = Color.white;
    public AudioClip voiceSound;

    [Header("Expressions")]
    public Sprite[] expressions;
    // Contoh urutan index:
    // 0 = idle (mulut tutup)
    // 1 = talking (mulut buka)
    // 2 = happy
    // 3 = sad
    // dst...

    [Header("Default")]
    public int idleExpressionIndex = 0; // index saat diam
    public int talkingExpressionIndex = 1; // index saat berbicara
}