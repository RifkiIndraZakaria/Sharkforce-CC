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

    // --- TAMBAHAN BARU ---
    [Header("Menu / UI Setting")]
    [Tooltip("Centang jika tutorial ini terjadi di Main Menu atau UI (tanpa player/boss)")]
    public bool isMenuTutorial = false;
    [Tooltip("Apakah game perlu di-pause (Time.timeScale = 0)? Hilangkan centang untuk animasi menu yang butuh timeScale 1")]
    public bool pauseGame = true;
    // ---------------------

    [Header("Objectives")]
    public ObjectiveData[] objectives;

    [Header("Selesai saat")]
    public bool requireAllObjectives = true;

    [Header("Boss")]
    public bool triggerBossOnComplete = false;

    [Header("Player Setting")]
    public bool playerInvincible = false;
    public int objectiveScoreReward = 50;

    [Header("Cutscene setelah selesai (opsional)")]
    public VideoClip cutsceneClip;

    [Header("Dialog setelah selesai (opsional)")]
    public DialogueScene completionDialogue;

    [Header("Setelah selesai")]
    public float completionDelay = 0.5f;
    public float delayBeforeNextStep = 1f;
    public AudioClip completionSound;
}

// ════════════════════════════════════════════════════════════════
// ObjectiveData
// ════════════════════════════════════════════════════════════════

[System.Serializable]
public class ObjectiveData
{
    [Tooltip("Teks yang tampil di panel objective.")]
    public string objectiveDescription;

    public TutorialObjectiveType objectiveType;

    [Tooltip("Berapa kali objective harus terpenuhi.")]
    public int requiredCount = 1;

    // ── DestroyObject / EnterZone / Custom ───────────────────────
    [Header("ID — untuk DestroyObject / EnterZone / Custom")]
    [Tooltip("ID unik yang cocok dengan ObjectiveTarget.objectiveId di scene,\n" +
             "atau string di ReportCustomObjective().\n" +
             "Contoh: 'sampah_kaleng_1', 'zona_air', 'boss_defeated'")]
    public string objectiveId;

    // ── DestroyByTag / CollectItem ────────────────────────────────
    [Header("Tag — untuk DestroyByTag / CollectItem")]
    [Tooltip("Tag Unity dari target.\nContoh: 'Trash', 'Collectible'")]
    public string targetTag;

    // ── Move ──────────────────────────────────────────────────────
    [Header("Move")]
    [Tooltip("Arah gerak yang harus dituju. Contoh: (1,0) = kanan.")]
    public Vector2 moveDirection;
    [Tooltip("Jarak minimum ke arah moveDirection.")]
    public float moveDistance = 3f;

    // ── ReachPosition ─────────────────────────────────────────────
    [Header("ReachPosition")]
    [Tooltip("Transform tujuan. Drag GameObject dari scene ke sini.")]
    public Transform targetPosition;
    [Tooltip("Radius agar dianggap sudah sampai.")]
    public float reachRadius = 1.5f;

    // ── SurviveTime ───────────────────────────────────────────────
    [Header("SurviveTime")]
    [Tooltip("Berapa detik player harus bertahan.")]
    public float surviveSeconds = 10f;

    // ── Runtime (disembunyikan dari Inspector) ────────────────────
    [HideInInspector] public int currentCount = 0;
    [HideInInspector] public float surviveTimer = 0f;

    public bool IsCompleted => currentCount >= requiredCount;

    public void Reset()
    {
        currentCount = 0;
        surviveTimer = 0f;
    }
}