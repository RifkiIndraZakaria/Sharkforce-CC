using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.Text;
using static UnityEditor.FilePathAttribute;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Data")]
    [SerializeField] private DialogueScene currentScene;

    [Header("References")]
    [SerializeField] private DialogueUI dialogueUI;
    [SerializeField] private CharacterUI leftCharacterUI;
    [SerializeField] private CharacterUI rightCharacterUI;
    [SerializeField] private LocationUI locationUI;
    [SerializeField] private DialogueLogUI logUI;

    [Header("Auto")]
    [SerializeField] private float defaultAutoDelay = 2f;

    private int currentLineIndex = 0;
    private bool isTyping = false;
    private bool isAuto = false;
    private bool isLog = false;
    private Coroutine autoCoroutine;
    private Coroutine typeCoroutine;

    // Riwayat dialog untuk log
    private List<(string name, string text, Color color)> dialogueHistory
        = new List<(string, string, Color)>();

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Fade in saat scene pertama dimuat
        Transition.Instance?.FadeIn();
        StartDialogue(currentScene);
    }

    public void StartDialogue(DialogueScene scene)
    {
        currentScene = scene;
        currentLineIndex = 0;
        dialogueHistory.Clear();

        locationUI.SetLocation(scene.locationName, scene.background);

        if (scene.musicClip != null)
            SoundManager.Instance?.PlayMusic(scene.musicClip, 1f,
                                             scene.forceRestartMusic);

        // Slide in karakter pertama di masing-masing sisi
        leftCharacterUI.SlideIn(scene.leftCharacters, 0);
        rightCharacterUI.SlideIn(scene.rightCharacters, 0);

        ShowLine(currentLineIndex);
    }

    private void ShowLine(int index)
    {
        if (index >= currentScene.lines.Length)
        {
            EndDialogue();
            return;
        }

        DialogueLine line = currentScene.lines[index];
        bool leftSpeaking = line.speakerSide == DialogueLine.CharacterSide.Left;

        // Tutup clue dari baris sebelumnya kalau masih tampil
        ClueImageUI.Instance?.Hide();

        // Update karakter
        leftCharacterUI.UpdateCharacter(currentScene.leftCharacters,
            line.leftCharacterIndex, line.expressionIndex, leftSpeaking);
        rightCharacterUI.UpdateCharacter(currentScene.rightCharacters,
            line.rightCharacterIndex, line.expressionIndex, !leftSpeaking);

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

        string charName = line.character != null ? line.character.characterName : "";
        Color nameCol = line.character != null ? line.character.nameColor : Color.white;
        dialogueHistory.Add((charName, line.text, nameCol));

        // Tampilkan clue jika ada
        if (line.clueImage != null)
        {
            if (line.waitForClose)
            {
                // --- UBAH BARIS INI ---
                ClueImageUI.Instance?.Show(line.clueImage, line.clueCaption, line.clueSound,
                    onClose: () => dialogueUI.ShowNextIndicator(true));
                dialogueUI.ShowNextIndicator(false);
            }
            else
            {
                // --- UBAH BARIS INI ---
                ClueImageUI.Instance?.Show(line.clueImage, line.clueCaption, line.clueSound);
            }
        }
    }

    private IEnumerator TypewriterEffect(DialogueLine line)
    {
        isTyping = true;

        string charName = line.character != null ? line.character.characterName : "";
        Color nameCol = line.character != null ? line.character.nameColor : Color.white;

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

        // Tampilkan next indicator hanya kalau tidak menunggu clue ditutup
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

    public void NextLine()
    {
        if (isLog) return;

        if (isTyping)
        {
            // Skip typewriter — tampilkan teks penuh langsung
            StopCoroutine(typeCoroutine);
            DialogueLine line = currentScene.lines[currentLineIndex];
            dialogueUI.SetText(line.text);
            isTyping = false;
            dialogueUI.ShowNextIndicator(true);

            if (isAuto)
            {
                float delay = line.autoDelay > 0 ? line.autoDelay : defaultAutoDelay;
                autoCoroutine = StartCoroutine(AutoAdvance(delay));
            }
            return;
        }

        if (autoCoroutine != null) StopCoroutine(autoCoroutine);

        currentLineIndex++;
        dialogueUI.ShowNextIndicator(false);
        ShowLine(currentLineIndex);
    }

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

    private void EndDialogue()
    {
        if (currentScene.nextDialogueScene != null)
        {
            Transition.Instance?.TransitionToDialogue(
                currentScene.nextDialogueScene,
                currentScene.nextDialogueScene.transitionText,    // dari asset
                currentScene.nextDialogueScene.subTransitionText  // dari asset
            );
            return;
        }

        if (!string.IsNullOrEmpty(currentScene.nextSceneName))
        {
            Transition.Instance?.TransitionToScene(
                currentScene.nextSceneName,
                currentScene.transitionText,
                currentScene.subTransitionText
            );
            return;
        }

        BossManager.Instance?.StartBattle();
    }
}