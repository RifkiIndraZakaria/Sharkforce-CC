using UnityEngine;

public partial class DialogueManager
{
    private void PlaySceneMusic(DialogueScene scene)
    {
        if (scene.musicClip != null)
            SoundManager.Instance?.PlayMusic(scene.musicClip, 1f, scene.forceRestartMusic);
    }

    private void SetDialogueCanvasVisible(bool isVisible)
    {
        if (dialogueCanvasGroup == null)
            return;

        dialogueCanvasGroup.alpha = isVisible ? 1f : 0f;
        dialogueCanvasGroup.interactable = isVisible;
        dialogueCanvasGroup.blocksRaycasts = isVisible;
    }

    private bool TryGetDialogueLine(int index, out DialogueLine line)
    {
        line = null;

        if (currentScene == null)
        {
            Debug.LogWarning("ShowLine: currentScene null!");
            return false;
        }

        if (currentScene.lines == null || currentScene.lines.Length == 0)
        {
            Debug.LogWarning("ShowLine: lines null atau kosong!");
            return false;
        }

        if (index >= currentScene.lines.Length)
        {
            EndDialogue();
            return false;
        }

        line = currentScene.lines[index];
        if (line != null)
            return true;

        Debug.LogWarning($"ShowLine: line[{index}] null!");
        NextLine();
        return false;
    }

    private void UpdateCharacterVisuals(DialogueLine line, bool leftSpeaking)
    {
        if (currentScene.leftCharacters != null)
        {
            leftCharacterUI.UpdateCharacter(
                currentScene.leftCharacters,
                line.leftCharacterIndex,
                line.expressionIndex,
                leftSpeaking);
        }

        if (currentScene.rightCharacters != null)
        {
            rightCharacterUI.UpdateCharacter(
                currentScene.rightCharacters,
                line.rightCharacterIndex,
                line.expressionIndex,
                !leftSpeaking);
        }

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
    }

    private void AddLineToHistory(DialogueLine line)
    {
        string charName = line.character != null ? line.character.characterName : "";
        Color nameColor = line.character != null ? line.character.nameColor : Color.white;
        dialogueHistory.Add((charName, line.text, nameColor));
    }

    private void ShowClueIfAny(DialogueLine line)
    {
        if (line.clueImage == null)
            return;

        if (line.waitForClose)
        {
            ClueImageUI.Instance?.Show(
                line.clueImage,
                line.clueCaption,
                line.clueSound,
                onClose: () => dialogueUI.ShowNextIndicator(true));
            dialogueUI.ShowNextIndicator(false);
            return;
        }

        ClueImageUI.Instance?.Show(line.clueImage, line.clueCaption, line.clueSound);
    }

    private float GetAutoDelay(DialogueLine line)
    {
        return line.autoDelay > 0 ? line.autoDelay : defaultAutoDelay;
    }

    private void StopAutoCoroutine()
    {
        if (autoCoroutine == null)
            return;

        StopCoroutine(autoCoroutine);
        autoCoroutine = null;
    }
}
