using UnityEngine;

[CreateAssetMenu(fileName = "TutorialStep",
                 menuName = "Game/Tutorial/Tutorial Step")]
public class TutorialStep : ScriptableObject
{
    [Header("Guide")]
    public bool showGuide = true;
    public Sprite guideSprite;
    public string guideName;

    [Header("Teks")]
    [TextArea(2, 5)]
    public string tutorialText;
    public bool waitForInput = true;

    [Header("Objectives — bisa lebih dari satu")]
    public ObjectiveData[] objectives;

    [Header("Selesai saat")]
    public bool requireAllObjectives = true; // true = semua harus selesai
                                             // false = cukup satu saja

    [Header("Player Setting")]
    public bool playerInvincible = false;
    public int objectiveScoreReward = 50;

    [Header("Setelah selesai")]
    public float completionDelay = 0.5f;
    public float delayBeforeNextStep = 1f;
    public AudioClip completionSound;
}

[System.Serializable]
public class ObjectiveData
{
    public string objectiveDescription; // teks yang ditampilkan
    public TutorialObjectiveType objectiveType;
    public int requiredCount = 1;
    public string targetTag;            // tag target (untuk Destroy/Collect)
    public Vector2 moveDirection;        // untuk Move objective
    public float moveDistance = 3f;

    [HideInInspector]
    public int currentCount = 0; // progress saat ini

    public bool IsCompleted => currentCount >= requiredCount;

    public void Reset() { currentCount = 0; }
}