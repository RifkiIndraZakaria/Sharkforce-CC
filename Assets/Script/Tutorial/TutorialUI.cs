using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialUI : MonoBehaviour
{
    [Header("Panel Utama")]
    [SerializeField] private CanvasGroup mainCanvasGroup;
    [SerializeField] private RectTransform mainPanel;

    [Header("Guide")]
    [SerializeField] private Image guideImage;
    [SerializeField] private TMP_Text guideNameText;

    [Header("Teks & Tombol")]
    [SerializeField] private TMP_Text tutorialText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TMP_Text confirmButtonText;

    [Header("Objective")]
    [SerializeField] private CanvasGroup objectiveCanvasGroup;
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private Transform objectiveContainer;
    [SerializeField] private GameObject objectiveEntryPrefab;
    [SerializeField] private GameObject objectiveCompleteEffect;

    [Header("Animasi")]
    [SerializeField] private float fadeDuration = 0.4f;
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField] private float slideOffset = 250f;

    private Vector2 panelOriginalPos;
    private Coroutine currentAnimation;
    private List<ObjectiveEntryUI> objectiveEntries = new List<ObjectiveEntryUI>();
    private bool isShowingObjectiveOnly = false;

    private void Awake()
    {
        panelOriginalPos = mainPanel.anchoredPosition;

        mainCanvasGroup.alpha = 0f;
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        if (objectiveCanvasGroup != null)
            objectiveCanvasGroup.alpha = 0f;

        objectivePanel.SetActive(false);
        objectiveCompleteEffect.SetActive(false);

        confirmButton.onClick.RemoveAllListeners();
        confirmButton.onClick.AddListener(
            () => TutorialManager.Instance?.OnPlayerConfirm());
    }

    // ==============================
    // Show
    // ==============================

    public void ShowStep(TutorialStep step)
    {
        isShowingObjectiveOnly = false;

        guideImage.gameObject.SetActive(
            step.showGuide && step.guideSprite != null);
        guideNameText.gameObject.SetActive(
            step.showGuide && !string.IsNullOrEmpty(step.guideName));

        if (step.showGuide)
        {
            guideImage.sprite = step.guideSprite;
            guideNameText.text = step.guideName;
        }

        tutorialText.text = step.tutorialText;
        objectivePanel.SetActive(false);

        bool hasObjectives = step.objectives != null &&
                             step.objectives.Length > 0;
        confirmButtonText.text = hasObjectives ? "" : "";

        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(AnimateShowPanel());
    }

    public void ShowObjectives(ObjectiveData[] objectives)
    {
        if (objectiveContainer == null || objectiveEntryPrefab == null)
        {
            Debug.LogError("objectiveContainer atau objectiveEntryPrefab NULL!");
            return;
        }

        isShowingObjectiveOnly = false;
        objectivePanel.SetActive(true);

        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.alpha = 1f;
            objectiveCanvasGroup.interactable = true;
            objectiveCanvasGroup.blocksRaycasts = true;
        }

        SpawnObjectiveEntries(objectives);

        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(AnimateToObjectiveMode());
    }

    public void ShowObjectivesOnly(ObjectiveData[] objectives)
    {
        if (objectiveContainer == null || objectiveEntryPrefab == null)
        {
            Debug.LogError("objectiveContainer atau objectiveEntryPrefab NULL!");
            return;
        }

        isShowingObjectiveOnly = true;

        mainCanvasGroup.alpha = 0f;
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        objectivePanel.SetActive(true);
        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.alpha = 1f;
            objectiveCanvasGroup.interactable = true;
            objectiveCanvasGroup.blocksRaycasts = true;
        }

        SpawnObjectiveEntries(objectives);

        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(FadeInObjectiveOnly());
    }

    // ==============================
    // Spawn entries
    // ==============================

    private void SpawnObjectiveEntries(ObjectiveData[] objectives)
    {
        foreach (Transform child in objectiveContainer)
            Destroy(child.gameObject);
        objectiveEntries.Clear();

        foreach (var obj in objectives)
        {
            GameObject go = Instantiate(objectiveEntryPrefab,
                            objectiveContainer);
            ObjectiveEntryUI entry = go.GetComponent<ObjectiveEntryUI>();

            if (entry == null)
            {
                Debug.LogError("ObjectiveEntryUI tidak ditemukan di prefab!");
                continue;
            }

            entry.Setup(obj);
            objectiveEntries.Add(entry);
        }
    }

    // ==============================
    // Update progress
    // ==============================

    /// <summary>
    /// Update progress berdasarkan ObjectiveData.
    /// Otomatis pilih format teks yang sesuai dengan tipe objective.
    /// </summary>
    public void UpdateObjectiveProgress(ObjectiveData obj)
    {
        foreach (var entry in objectiveEntries)
        {
            if (entry.ObjectiveData != obj) continue;

            // SurviveTime menampilkan detik, bukan count
            if (obj.objectiveType == TutorialObjectiveType.SurviveTime)
            {
                int elapsed = Mathf.RoundToInt(obj.surviveTimer);
                int total = Mathf.RoundToInt(obj.surviveSeconds);
                entry.UpdateProgressText($"{elapsed} / {total} detik");
            }
            else
            {
                entry.UpdateProgress(obj.currentCount, obj.requiredCount);
            }
            break;
        }
    }

    /// <summary>
    /// Update progress SurviveTime secara eksplisit dari TutorialManager.
    /// </summary>
    public void UpdateSurviveProgress(ObjectiveData obj,
                                       int elapsed, int total)
    {
        foreach (var entry in objectiveEntries)
        {
            if (entry.ObjectiveData != obj) continue;
            entry.UpdateProgressText($"{elapsed} / {total} detik");
            break;
        }
    }

    public void ShowSingleObjectiveComplete(ObjectiveData obj)
    {
        foreach (var entry in objectiveEntries)
            if (entry.ObjectiveData == obj)
                entry.SetCompleted();
    }

    public void ShowAllObjectivesComplete()
    {
        objectiveCompleteEffect.SetActive(true);
        StartCoroutine(HideCompleteEffect());
    }

    private IEnumerator HideCompleteEffect()
    {
        yield return new WaitForSecondsRealtime(0.8f);
        objectiveCompleteEffect.SetActive(false);
    }

    public void ShowObjectiveComplete()
    {
        StartCoroutine(ObjectiveCompleteEffect());
    }

    // ==============================
    // Hide
    // ==============================

    public void HidePanel()
    {
        if (currentAnimation != null) StopCoroutine(currentAnimation);

        if (isShowingObjectiveOnly)
            currentAnimation = StartCoroutine(AnimateHideObjectiveOnly());
        else
            currentAnimation = StartCoroutine(AnimateHidePanel());

        confirmButton.interactable = false;
        isShowingObjectiveOnly = false;
    }

    // ==============================
    // Animasi
    // ==============================

    private IEnumerator AnimateShowPanel()
    {
        mainCanvasGroup.blocksRaycasts = true;
        confirmButton.interactable = false;

        Vector2 startPos = new Vector2(
            panelOriginalPos.x, panelOriginalPos.y - slideOffset);
        mainPanel.anchoredPosition = startPos;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easeT = 1f + c3 * Mathf.Pow(t - 1f, 3f)
                              + c1 * Mathf.Pow(t - 1f, 2f);

            mainPanel.anchoredPosition = Vector2.LerpUnclamped(
                startPos, panelOriginalPos, easeT);

            float fadeT = Mathf.Clamp01(elapsed / fadeDuration);
            mainCanvasGroup.alpha = Mathf.Lerp(0f, 1f, fadeT);
            yield return null;
        }

        mainPanel.anchoredPosition = panelOriginalPos;
        mainCanvasGroup.alpha = 1f;
        mainCanvasGroup.interactable = true;
        confirmButton.interactable = true;
    }

    private IEnumerator AnimateToObjectiveMode()
    {
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.alpha = 1f;
            objectiveCanvasGroup.interactable = true;
            objectiveCanvasGroup.blocksRaycasts = true;
        }

        float elapsed = 0f;
        float startAlpha = mainCanvasGroup.alpha;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            mainCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }
        mainCanvasGroup.alpha = 0f;
    }

    private IEnumerator FadeInObjectiveOnly()
    {
        if (objectiveCanvasGroup == null) yield break;

        mainCanvasGroup.alpha = 0f;
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        objectiveCanvasGroup.alpha = 0f;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            objectiveCanvasGroup.alpha = Mathf.Lerp(0f, 1f,
                elapsed / fadeDuration);
            yield return null;
        }

        objectiveCanvasGroup.alpha = 1f;
        objectiveCanvasGroup.interactable = true;
        objectiveCanvasGroup.blocksRaycasts = true;
    }

    private IEnumerator AnimateHideObjectiveOnly()
    {
        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.interactable = false;
            objectiveCanvasGroup.blocksRaycasts = false;
        }

        float elapsed = 0f;
        float startAlpha = objectiveCanvasGroup?.alpha ?? 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            if (objectiveCanvasGroup != null)
                objectiveCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        if (objectiveCanvasGroup != null)
            objectiveCanvasGroup.alpha = 0f;
        objectivePanel.SetActive(false);
    }

    private IEnumerator AnimateHidePanel()
    {
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.interactable = false;
            objectiveCanvasGroup.blocksRaycasts = false;
        }

        float elapsed = 0f;
        float startAlphaMain = mainCanvasGroup.alpha;
        float startAlphaObj = objectiveCanvasGroup?.alpha ?? 0f;
        Vector2 startPos = mainPanel.anchoredPosition;
        Vector2 targetPos = new Vector2(
            panelOriginalPos.x,
            panelOriginalPos.y - slideOffset / 2f);

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float e = t * t;

            mainPanel.anchoredPosition = Vector2.LerpUnclamped(
                startPos, targetPos, e);
            mainCanvasGroup.alpha = Mathf.Lerp(startAlphaMain, 0f, t);

            if (objectiveCanvasGroup != null)
                objectiveCanvasGroup.alpha = Mathf.Lerp(startAlphaObj, 0f, t);

            yield return null;
        }

        mainCanvasGroup.alpha = 0f;
        if (objectiveCanvasGroup != null)
            objectiveCanvasGroup.alpha = 0f;
        objectivePanel.SetActive(false);
    }

    private IEnumerator ObjectiveCompleteEffect()
    {
        objectiveCompleteEffect.SetActive(true);
        yield return new WaitForSecondsRealtime(0.8f);
        objectiveCompleteEffect.SetActive(false);
    }
}