using UnityEngine;

[CreateAssetMenu(fileName = "TutorialStep",
                 menuName = "Game/Tutorial/Tutorial Step")]
public class TutorialStep : ScriptableObject
{
    [Header("Guide")]
    public Sprite guideSprite;       // sprite karakter guide
    public string guideName;         // nama karakter guide

    [Header("Teks")]
    [TextArea(2, 5)]
    public string tutorialText;      // penjelasan tutorial
    public bool waitForInput;      // true = tunggu klik sebelum mulai objective

    [Header("Objective")]
    public TutorialObjectiveType objectiveType = TutorialObjectiveType.None;
    public string objectiveDescription;       // teks objective di UI
    public int requiredCount = 1;       // jumlah yang harus diselesaikan
    public string targetTag;                  // tag object target (untuk Destroy/Collect)

    [Header("Player Setting")]
    public bool playerInvincible = true; // default invincible saat tutorial

    [Header("Move Objective")]
    public Vector2 moveDirection;              // arah yang harus dituju
    public float moveDistance = 3f;      // jarak minimum

    [Header("Setelah selesai")]
    public float completionDelay = 0.5f; // jeda sebelum step berikutnya
    public float delayBeforeNextStep = 1f;   // jeda setelah panel hilang
    public int objectiveScoreReward = 50;  // skor per objective selesai
    public AudioClip completionSound;
}