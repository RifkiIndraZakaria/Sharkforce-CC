using UnityEngine;
using UnityEngine.Video;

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
    public bool requireAllObjectives = true;

    [Header("Boss")]
    public bool triggerBossOnComplete = false;

    [Header("Player Setting")]
    public bool playerInvincible = false;
    public int objectiveScoreReward = 50;

    // ── BARU: Cutscene & Dialog setelah step selesai ──────────────

    [Header("Cutscene setelah selesai (opsional)")]
    [Tooltip("Video yang diputar setelah objective/panel step ini selesai. " +
             "Kosongkan jika tidak ada cutscene.")]

    public VideoClip cutsceneClip;

    [Header("Dialog setelah selesai (opsional)")]
    [Tooltip("Dialog yang diputar setelah cutscene (atau langsung setelah " +
             "step selesai jika tidak ada cutscene). Kosongkan jika tidak perlu.")]
    public DialogueScene completionDialogue;

    // ─────────────────────────────────────────────────────────────

    [Header("Setelah selesai")]
    public float completionDelay = 0.5f;
    public float delayBeforeNextStep = 1f;
    public AudioClip completionSound;
}

[System.Serializable]
public class ObjectiveData
{
    public string objectiveDescription;
    public TutorialObjectiveType objectiveType;
    public int requiredCount = 1;
    public string targetTag;
    public Vector2 moveDirection;
    public float moveDistance = 3f;

    [HideInInspector]
    public int currentCount = 0;

    public bool IsCompleted => currentCount >= requiredCount;

    public void Reset() { currentCount = 0; }
}