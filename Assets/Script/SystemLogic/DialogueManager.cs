using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }
    public bool IsDialogueActive { get; private set; }

    [Header("Data")]
    [SerializeField] private DialogueScene currentScene;

    [Header("References")]
    [SerializeField] private DialogueUI dialogueUI;
    [SerializeField] private CharacterUI leftCharacterUI;
    [SerializeField] private CharacterUI rightCharacterUI;
    [SerializeField] private LocationUI locationUI;
    [SerializeField] private DialogueLogUI logUI;
    [SerializeField] private CanvasGroup dialogueCanvasGroup;

    [Header("Auto")]
    [SerializeField] private float defaultAutoDelay = 2f;

    private int currentLineIndex = 0;
    private bool isTyping = false;
    private bool isAuto = false;
    private bool isLog = false;
    private Coroutine autoCoroutine;
    private Coroutine typeCoroutine;

    private List<(string name, string text, Color color)> dialogueHistory
        = new List<(string, string, Color)>();

    private void Awake()
    {
        Instance = this;

        if (dialogueCanvasGroup != null)
        {
            dialogueCanvasGroup.alpha = 0f;
            dialogueCanvasGroup.interactable = false;
            dialogueCanvasGroup.blocksRaycasts = false;
        }
    }

    private void Start()
    {
        Transition.Instance?.FadeIn();

        if (TutorialManager.Instance == null && currentScene != null)
            StartDialogue(currentScene);
    }

    // ==============================
    // Start Dialog
    // ==============================

    public void StartDialogue(DialogueScene scene)
    {
        if (scene == null) return;
        StartCoroutine(StartDialogueSequence(scene));
    }

    /// <summary>
    /// Urutan lengkap:
    ///   1. Putar introCutscene jika ada
    ///   2. Tampilkan dialog
    /// </summary>
    private IEnumerator StartDialogueSequence(DialogueScene scene)
    {
        // ── 1. CUTSCENE INTRO sebelum dialog ──────────────────────
        if (scene.introCutscene != null)
        {
            if (CutscenePlayer.Instance != null)
            {
                yield return StartCoroutine(
                    CutscenePlayer.Instance.PlayCutscene(scene.introCutscene));
            }
            else
            {
                Debug.LogWarning("[DialogueManager] introCutscene diisi tapi " +
                                 "CutscenePlayer tidak ada di scene!");
            }
        }

        // ── 2. Tampilkan canvas dialog ─────────────────────────────
        if (dialogueCanvasGroup != null)
        {
            dialogueCanvasGroup.alpha = 1f;
            dialogueCanvasGroup.interactable = true;
            dialogueCanvasGroup.blocksRaycasts = true;
        }

        IsDialogueActive = true;
        currentScene = scene;
        currentLineIndex = 0;
        dialogueHistory.Clear();

        locationUI.SetLocation(scene.locationName, scene.background);

        if (scene.musicClip != null)
            SoundManager.Instance?.PlayMusic(scene.musicClip, 1f,
                                             scene.forceRestartMusic);

        leftCharacterUI.SlideIn(scene.leftCharacters, 0);
        rightCharacterUI.SlideIn(scene.rightCharacters, 0);

        ShowLine(currentLineIndex);
    }

    // ==============================
    // Show Line
    // ==============================

    private void ShowLine(int index)
    {
        if (currentScene == null)
        {
            Debug.LogWarning("ShowLine: currentScene null!");
            return;
        }

        if (currentScene.lines == null || currentScene.lines.Length == 0)
        {
            Debug.LogWarning("ShowLine: lines null atau kosong!");
            return;
        }

        if (index >= currentScene.lines.Length)
        {
            EndDialogue();
            return;
        }

        DialogueLine line = currentScene.lines[index];

        if (line == null)
        {
            Debug.LogWarning($"ShowLine: line[{index}] null!");
            NextLine();
            return;
        }

        bool leftSpeaking = line.speakerSide ==
                            DialogueLine.CharacterSide.Left;

        ClueImageUI.Instance?.Hide();

        if (currentScene.leftCharacters != null)
            leftCharacterUI.UpdateCharacter(
                currentScene.leftCharacters,
                line.leftCharacterIndex,
                line.expressionIndex,
                leftSpeaking);

        if (currentScene.rightCharacters != null)
            rightCharacterUI.UpdateCharacter(
                currentScene.rightCharacters,
                line.rightCharacterIndex,
                line.expressionIndex,
                !leftSpeaking);

        leftCharacterUI.SetHighlight(leftSpeaking);
        rightCharacterUI.SetHighlight(!leftSpeaking);

        if (leftSpeaking)
        {
            leftCharacterUI.SetExpression(line.expressionIndex);
            rightCharacterUI.SetIdle();
        }
        else
        {
            rightCharacterUI.SetExpression(line.expressionIndex);
            leftCharacterUI.SetIdle();
        }

        if (typeCoroutine != null) StopCoroutine(typeCoroutine);
        typeCoroutine = StartCoroutine(TypewriterEffect(line));

        string charName = line.character != null
                          ? line.character.characterName : "";
        Color nameCol = line.character != null
                          ? line.character.nameColor : Color.white;
        dialogueHistory.Add((charName, line.text, nameCol));

        if (line.clueImage != null)
        {
            if (line.waitForClose)
            {
                ClueImageUI.Instance?.Show(line.clueImage,
                    line.clueCaption, line.clueSound,
                    onClose: () => dialogueUI.ShowNextIndicator(true));
                dialogueUI.ShowNextIndicator(false);
            }
            else
            {
                ClueImageUI.Instance?.Show(line.clueImage,
                    line.clueCaption, line.clueSound);
            }
        }
    }

    // ==============================
    // Typewriter
    // ==============================

    private IEnumerator TypewriterEffect(DialogueLine line)
    {
        isTyping = true;

        string charName = line.character != null
                          ? line.character.characterName : "";
        Color nameCol = line.character != null
                          ? line.character.nameColor : Color.white;

        dialogueUI.SetSpeaker(charName, nameCol);
        dialogueUI.SetText("");

        AudioClip typeSound = line.character?.voiceSound;

        for (int i = 0; i < line.text.Length; i++)
        {
            dialogueUI.SetText(line.text.Substring(0, i + 1));

            if (typeSound != null && i % 2 == 0)
                SoundManager.Instance?.PlaySFX(typeSound);

            yield return new WaitForSeconds(0.03f);
        }

        isTyping = false;

        if (line.clueImage == null || !line.waitForClose)
            dialogueUI.ShowNextIndicator(true);

        if (isAuto)
        {
            float delay = line.autoDelay > 0 ? line.autoDelay : defaultAutoDelay;
            autoCoroutine = StartCoroutine(AutoAdvance(delay));
        }
    }

    private IEnumerator AutoAdvance(float delay)
    {
        yield return new WaitForSeconds(delay);
        NextLine();
    }

    // ==============================
    // Next Line
    // ==============================

    public void NextLine()
    {
        if (!IsDialogueActive) return;
        if (currentScene == null) return;
        if (isLog) return;

        if (isTyping)
        {
            StopCoroutine(typeCoroutine);
            DialogueLine line = currentScene.lines[currentLineIndex];
            dialogueUI.SetText(line.text);
            isTyping = false;
            dialogueUI.ShowNextIndicator(true);

            if (isAuto)
            {
                float delay = line.autoDelay > 0
                              ? line.autoDelay : defaultAutoDelay;
                autoCoroutine = StartCoroutine(AutoAdvance(delay));
            }
            return;
        }

        if (autoCoroutine != null) StopCoroutine(autoCoroutine);

        currentLineIndex++;
        dialogueUI.ShowNextIndicator(false);
        ShowLine(currentLineIndex);
    }

    // ==============================
    // Auto & Log toggle
    // ==============================

    public void ToggleAuto()
    {
        isAuto = !isAuto;
        dialogueUI.SetAutoIndicator(isAuto);

        if (isAuto && !isTyping)
        {
            DialogueLine line = currentScene.lines[currentLineIndex];
            float delay = line.autoDelay > 0 ? line.autoDelay : defaultAutoDelay;
            autoCoroutine = StartCoroutine(AutoAdvance(delay));
        }
        else if (!isAuto && autoCoroutine != null)
        {
            StopCoroutine(autoCoroutine);
        }
    }

    public void ToggleLog()
    {
        isLog = !isLog;
        logUI.SetVisible(isLog, dialogueHistory);
    }

    // ==============================
    // End Dialog
    // ==============================

    private void EndDialogue()
    {
        IsDialogueActive = false;

        // Sembunyikan canvas dialog
        if (dialogueCanvasGroup != null)
        {
            dialogueCanvasGroup.alpha = 0f;
            dialogueCanvasGroup.interactable = false;
            dialogueCanvasGroup.blocksRaycasts = false;
        }

        // ── Jalankan sequence akhir di coroutine ──
        // Ini perlu coroutine karena ada kemungkinan outroCutscene
        // yang butuh yield return sebelum pindah scene/dialog.
        StartCoroutine(EndDialogueSequence());
    }

    /// <summary>
    /// Urutan setelah dialog selesai:
    ///   1. Putar outroCutscene jika ada
    ///   2. Lanjut ke nextDialogueScene / nextSceneName
    /// </summary>
    private IEnumerator EndDialogueSequence()
    {
        // ── 1. CUTSCENE OUTRO setelah dialog ──────────────────────
        if (currentScene.outroCutscene != null)
        {
            if (CutscenePlayer.Instance != null)
            {
                yield return StartCoroutine(
                    CutscenePlayer.Instance.PlayCutscene(
                        currentScene.outroCutscene));
            }
            else
            {
                Debug.LogWarning("[DialogueManager] outroCutscene diisi tapi " +
                                 "CutscenePlayer tidak ada di scene!");
            }
        }

        // ── 2. Lanjut ke dialog berikutnya ────────────────────────
        if (currentScene.nextDialogueScene != null)
        {
            Transition.Instance?.TransitionToDialogue(
                currentScene.nextDialogueScene,
                currentScene.nextDialogueScene.transitionText,
                currentScene.nextDialogueScene.subTransitionText);
            yield break;
        }

        // ── 3. Lanjut ke scene Unity berikutnya ───────────────────
        if (!string.IsNullOrEmpty(currentScene.nextSceneName))
        {
            Transition.Instance?.TransitionToScene(
                currentScene.nextSceneName,
                currentScene.transitionText,
                currentScene.subTransitionText);
            yield break;
        }

        // Tidak ada navigasi berikutnya — dialog benar-benar selesai.
        // IsDialogueActive sudah false, TutorialManager (jika ada)
        // akan melanjutkan lewat WaitUntil(!IsDialogueActive).
    }
}