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

        // Pastikan objective terlihat sejak awal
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
            Debug.LogError("ObjectiveContainer atau Prefab null!");
            return;
        }

        // Pastikan main panel tidak tampil
        mainCanvasGroup.alpha = 0f;
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        // Aktifkan objective panel
        objectivePanel.SetActive(true);
        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.alpha = 1f;
            objectiveCanvasGroup.interactable = true;
            objectiveCanvasGroup.blocksRaycasts = true;
        }

        SpawnObjectiveEntries(objectives);

        // Animasi fade in objective panel saja
        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(FadeInObjectiveOnly());
    }

    /// <summary>
    /// Menghapus semua entry objective lama dan men-spawn entry baru.
    /// Dipanggil oleh ShowObjectives dan ShowObjectivesOnly untuk
    /// menghindari duplikasi kode.
    /// </summary>
    private void SpawnObjectiveEntries(ObjectiveData[] objectives)
    {
        // Bersihkan entry lama
        foreach (Transform child in objectiveContainer)
            Destroy(child.gameObject);
        objectiveEntries.Clear();

        // Spawn entry baru
        foreach (var obj in objectives)
        {
            GameObject go = Instantiate(objectiveEntryPrefab, objectiveContainer);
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

    private IEnumerator FadeInObjectiveOnly()
    {
        if (objectiveCanvasGroup == null) yield break;

        // Paksa panel utama mati total agar tidak menutupi layar
        mainCanvasGroup.alpha = 0f;
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        objectiveCanvasGroup.alpha = 0f;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            objectiveCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            yield return null;
        }

        objectiveCanvasGroup.alpha = 1f;
        objectiveCanvasGroup.interactable = true;
        objectiveCanvasGroup.blocksRaycasts = true;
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

        // Nonaktifkan tombol saat panel disembunyikan
        confirmButton.interactable = false;
    }

    // ==========================================
    // Coroutine Animasi
    // ==========================================

    private IEnumerator AnimateShowPanel()
    {
        mainCanvasGroup.blocksRaycasts = true;
        confirmButton.interactable = false; // nonaktif selama animasi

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
        confirmButton.interactable = true; // aktif setelah animasi selesai
    }

    private IEnumerator AnimateToObjectiveMode()
    {
        // Langsung matikan interaksi panel utama agar tidak double klik
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        // PASTIKAN panel objective langsung tampil 100% dan bisa interaksi
        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.alpha = 1f;
            objectiveCanvasGroup.interactable = true;
            objectiveCanvasGroup.blocksRaycasts = true;
        }

        float elapsed = 0f;
        float startAlpha = mainCanvasGroup.alpha;

        // Fade out panel utama sepenuhnya
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            mainCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        mainCanvasGroup.alpha = 0f;
    }

    private IEnumerator AnimateHidePanel()
    {
        mainCanvasGroup.interactable = false;
        mainCanvasGroup.blocksRaycasts = false;

        // Sembunyikan objective panel juga
        if (objectiveCanvasGroup != null)
        {
            objectiveCanvasGroup.interactable = false;
            objectiveCanvasGroup.blocksRaycasts = false;
        }

        float elapsed = 0f;

        // --- PERBAIKAN DI SINI ---
        // Pisahkan nilai start alpha agar tidak meminjam nilai dari panel lain
        float mainStartAlpha = mainCanvasGroup.alpha;
        float objStartAlpha = objectiveCanvasGroup != null ? objectiveCanvasGroup.alpha : 0f;

        Vector2 startPos = mainPanel.anchoredPosition;
        Vector2 targetPos = new Vector2(panelOriginalPos.x, panelOriginalPos.y - (slideOffset / 2f));

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float e = t * t; // Efek ease-in sederhana

            // Animasikan posisi panel utama turun sedikit
            mainPanel.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, e);

            // --- PERBAIKAN DI SINI ---
            // Fade out masing-masing panel dari nilainya sendiri-sendiri
            mainCanvasGroup.alpha = Mathf.Lerp(mainStartAlpha, 0f, t);

            if (objectiveCanvasGroup != null)
                objectiveCanvasGroup.alpha = Mathf.Lerp(objStartAlpha, 0f, t);

            yield return null;
        }

        // Pastikan alpha benar-benar 0 di akhir animasi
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
