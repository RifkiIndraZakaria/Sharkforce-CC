using System.Collections;
using UnityEngine;
using DG.Tweening; // Jangan lupa tambahkan ini

public partial class DialogueManager
{
    private void PlaySceneMusic(DialogueScene scene)
    {
        if (scene.musicClip != null)
            SoundManager.Instance?.PlayMusic(scene.musicClip, 1f, scene.forceRestartMusic);
    }

    private void SetDialogueCanvasVisible(bool isVisible)
    {
        if (dialogueCanvasGroup == null) return;

        dialogueCanvasGroup.interactable = isVisible;
        dialogueCanvasGroup.blocksRaycasts = isVisible;

        float targetAlpha = isVisible ? 1f : 0f;

        // DOTween: Ubah alpha ke targetAlpha dalam waktu 0.3 detik
        dialogueCanvasGroup.DOFade(targetAlpha, 0.3f).SetEase(Ease.InOutQuad);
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
        if (currentScene != null &&
            currentScene.presentationMode == DialoguePresentationMode.TextOnly)
        {
            leftCharacterUI?.HideInstant();
            rightCharacterUI?.HideInstant();
            return;
        }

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

    private IEnumerator FadeDialogueCanvas(bool show)
    {
        float duration = 0.3f;
        float elapsed = 0f;
        float startAlpha = dialogueCanvasGroup.alpha;
        float targetAlpha = show ? 1f : 0f;

        // Asumsi panel dialog ada di child pertama, kita bisa tambahkan efek scale
        Transform panel = dialogueCanvasGroup.transform.GetChild(0);
        Vector3 startScale = show ? new Vector3(0.9f, 0.9f, 1f) : Vector3.one;
        Vector3 targetScale = show ? Vector3.one : new Vector3(0.9f, 0.9f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = t * t * (3f - 2f * t); // Smoothstep

            dialogueCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, easedT);
            if (panel != null) panel.localScale = Vector3.Lerp(startScale, targetScale, easedT);

            yield return null;
        }

        dialogueCanvasGroup.alpha = targetAlpha;
        if (panel != null) panel.localScale = targetScale;
    }

    private void ConfigurePresentation(DialogueScene scene)
    {
        if (scene == null)
            return;

        if (scene.presentationMode == DialoguePresentationMode.TextOnly)
        {
            locationUI?.HideInstant();
            leftCharacterUI?.HideInstant();
            rightCharacterUI?.HideInstant();
            return;
        }

        locationUI?.SetLocation(scene.locationName, scene.background, scene.useTransparentBackground);
        leftCharacterUI?.SlideIn(scene.leftCharacters, 0);
        rightCharacterUI?.SlideIn(scene.rightCharacters, 0);
    }

    private void RestorePresentationDefaults()
    {
        locationUI?.HideInstant();
        leftCharacterUI?.HideInstant();
        rightCharacterUI?.HideInstant();
    }
}

