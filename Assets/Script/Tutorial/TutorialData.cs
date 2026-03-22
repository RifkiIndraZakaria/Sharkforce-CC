using UnityEngine;

[CreateAssetMenu(fileName = "TutorialData",
                 menuName = "Game/Tutorial/Tutorial Data")]
public class TutorialData : ScriptableObject
{
    public string tutorialName;
    public TutorialStep[] steps;

    [Header("Setelah semua step selesai")]
    public bool showResult = true;  // tampilkan hasil atau langsung ke scene
    public string nextSceneName;            // scene setelah tutorial
}