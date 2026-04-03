using UnityEngine;

[CreateAssetMenu(fileName = "TutorialData",
                 menuName = "Game/Tutorial/Tutorial Data")]
public class TutorialData : ScriptableObject
{
    public string tutorialName;

    // --- TAMBAHAN BARU ---
    [Header("Pengaturan Eksekusi")]
    [Tooltip("Centang agar tutorial ini hanya dimainkan 1 kali selamanya")]
    public bool isOneTimeOnly = false;
    [Tooltip("ID Unik untuk save data (misal: 'Tut_Upgrade', 'Tut_MainMenu')")]
    public string tutorialId;
    // ---------------------

    public TutorialStep[] steps;

    [Header("Setelah semua step selesai")]
    public bool showResult = true;
    public string nextSceneName;
}