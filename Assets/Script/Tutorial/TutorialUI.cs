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
    [SerializeField] private CanvasGroup objectiveCanvasGroup; // Tambahkan ini di Inspector
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private Transform objectiveContainer; // parent semua entry
    [SerializeField] private GameObject objectiveEntryPrefab; // prefab satu baris
    [SerializeField] private GameObject objectiveCompleteEffect;

    [Header("Animasi")]
    [SerializeField] private float fadeDuration = 0.4f; // Sedikit dilamakan agar lebih smooth
    [SerializeField] private float slideDuration = 0.5f; // Durasi slide terpisah
    [SerializeField] private float slideOffset = 250f; // Jarak slide diperjauh agar lebih terasa

    private Vector2 panelOriginalPos;
    private Coroutine currentAnimation;
    private List<ObjectiveEntryUI> objectiveEntries = new List<ObjectiveEntryUI>();

    private void Awake()
    {
        panelOriginalPos = mainPanel.anchoredPosition;

        // Reset awal
        mainCanvasGroup.alpha = 0f;
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.alpha = 1f; // Pastikan objective selalu solid
        }

        objectivePanel.SetActive(false);
        objectiveCompleteEffect.SetActive(false);

        // Pastikan tidak add listener berkali-kali jika Awake dipanggil lagi
        confirmButton.onClick.RemoveAllListeners();
        confirmButton.onClick.AddListener(
            () => TutorialManager.Instance?.OnPlayerConfirm()
        );
    }

    public void ShowStep(TutorialStep step)
    {
        // Tampilkan atau sembunyikan guide
        guideImage.gameObject.SetActive(step.showGuide && step.guideSprite != null);
        guideNameText.gameObject.SetActive(step.showGuide && !string.IsNullOrEmpty(step.guideName));

        if (step.showGuide)
        {
            guideImage.sprite = step.guideSprite;
            guideNameText.text = step.guideName;
        }

        tutorialText.text = step.tutorialText;
        objectivePanel.SetActive(false);

        bool hasObjectives = step.objectives != null && step.objectives.Length > 0;
        confirmButtonText.text = hasObjectives ? "" : "";
        // Note: You can change the "" strings above if you want different text 
        // when there are objectives vs when there are no objectives.

        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(AnimateShowPanel());
    }

    public void ShowObjectives(ObjectiveData[] objectives)
    {
        //Debug.Log($"ShowObjectives dipanggil, count: {objectives?.Length}");
        //Debug.Log($"Container: {objectiveContainer}");
        //Debug.Log($"Prefab: {objectiveEntryPrefab}");

        if (objectiveContainer == null)
        {
            Debug.LogError("objectiveContainer NULL!");
            return;
        }

        if (objectiveEntryPrefab == null)
        {
            Debug.LogError("objectiveEntryPrefab NULL!");
            return;
        }

        objectivePanel.SetActive(true);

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
            Debug.Log($"Entry spawned: {obj.objectiveDescription}");
        }

        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(AnimateToObjectiveMode());
    }

    public void UpdateObjectiveProgress(ObjectiveData obj)
    {
        // Update hanya entry yang sesuai
        foreach (var entry in objectiveEntries)
            if (entry.ObjectiveData == obj)
                entry.UpdateProgress(obj.currentCount, obj.requiredCount);
    }

    public void ShowSingleObjectiveComplete(ObjectiveData obj)
    {
        // Tandai objective ini selesai tapi tidak hilangkan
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

    public void HidePanel()
    {
        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(AnimateHidePanel());
    }

    // ==========================================
    // Coroutine Animasi
    // ==========================================

    private IEnumerator AnimateShowPanel()
    {
        mainCanvasGroup.blocksRaycasts = true;

        Vector2 startPos = new Vector2(panelOriginalPos.x, panelOriginalPos.y - slideOffset);
        mainPanel.anchoredPosition = startPos;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);

            // Rumus Ease Out Back (Membuat efek memantul/bouncy sedikit di akhir)
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float easeT = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            // Pergerakan Slide
            mainPanel.anchoredPosition = Vector2.LerpUnclamped(startPos, panelOriginalPos, easeT);

            // Fade In (menggunakan durasi terpisah agar fade lebih cepat dari slide)
            float fadeT = Mathf.Clamp01(elapsed / fadeDuration);
            mainCanvasGroup.alpha = Mathf.Lerp(0f, 1f, fadeT);

            yield return null;
        }

        mainPanel.anchoredPosition = panelOriginalPos;
        mainCanvasGroup.alpha = 1f;
        mainCanvasGroup.interactable = true;
    }

    private IEnumerator AnimateToObjectiveMode()
    {
        // Tombol Confirm tidak bisa diklik lagi saat objective berjalan
        mainCanvasGroup.interactable = false;

        float elapsed = 0f;
        float startAlpha = mainCanvasGroup.alpha;
        float targetAlpha = 0.6f; // Panel utama memudar menjadi 60%

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            // Turunkan alpha panel utama
            mainCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);

            // Pastikan Objective Panel tetap 100% solid
            if (objectiveCanvasGroup != null)
            {
                objectiveCanvasGroup.alpha = 1f;
            }

            yield return null;
        }

        mainCanvasGroup.alpha = targetAlpha;
        if (objectiveCanvasGroup != null) objectiveCanvasGroup.alpha = 1f;
    }

    private IEnumerator AnimateHidePanel()
    {
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        float elapsed = 0f;
        float startAlpha = mainCanvasGroup.alpha;
        Vector2 startPos = mainPanel.anchoredPosition;
        Vector2 targetPos = new Vector2(panelOriginalPos.x, panelOriginalPos.y - (slideOffset / 2f)); // Turun sedikit saat sembunyi

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            // Ease In biasa untuk sembunyi
            float easeT = t * t;

            mainPanel.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, easeT);
            mainCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        mainCanvasGroup.alpha = 0f;
        objectivePanel.SetActive(false);
    }

    private IEnumerator ObjectiveCompleteEffect()
    {
        objectiveCompleteEffect.SetActive(true);
        yield return new WaitForSecondsRealtime(0.8f);
        objectiveCompleteEffect.SetActive(false);
    }
}