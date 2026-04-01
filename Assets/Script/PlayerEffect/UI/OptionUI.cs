using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class OptionUI : MonoBehaviour
{
    [Header("Music")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValueText;

    [Header("SFX")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValueText;

    [Header("Panel Animation")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform optionRectTransform;
    [SerializeField] private float slideDuration = 0.4f;
    [SerializeField] private float slideOffset = 150f; // Jarak slide dari kiri

    [Header("Reset Confirmation")]
    [SerializeField] private CanvasGroup resetConfirmCanvasGroup;
    [SerializeField] private Button resetConfirmButton;
    [SerializeField] private Button resetCancelButton;

    private bool isOpen = false;
    private bool isAnimating = false;
    private bool isResetPopupOpen = false;
    private Vector2 showPosition;
    private Vector2 hidePosition;

    private void Awake()
    {
        if (optionRectTransform != null)
        {
            // Set posisi show (posisi asli) dan hide (geser ke kiri)
            showPosition = optionRectTransform.anchoredPosition;
            hidePosition = new Vector2(showPosition.x - slideOffset, showPosition.y);

            // Setup awal agar panel tersembunyi
            optionRectTransform.anchoredPosition = hidePosition;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        SetResetPopupVisible(false);
    }

    private void Start()
    {
        if (resetConfirmButton != null)
            resetConfirmButton.onClick.AddListener(ConfirmResetData);

        if (resetCancelButton != null)
            resetCancelButton.onClick.AddListener(CloseResetConfirmation);
    }

    public void ToggleOption()
    {
        if (isAnimating) return; // Cegah spam klik
        if (isResetPopupOpen) return;

        if (isOpen)
            StartCoroutine(HidePanel());
        else
            StartCoroutine(ShowPanel());
    }

    private IEnumerator ShowPanel()
    {
        isAnimating = true;
        isOpen = true;
        canvasGroup.blocksRaycasts = true;

        LoadCurrentValues(); // Load nilai audio sesaat sebelum panel muncul

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // Ease out cubic

            optionRectTransform.anchoredPosition = Vector2.LerpUnclamped(hidePosition, showPosition, eased);
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

            yield return null;
        }

        optionRectTransform.anchoredPosition = showPosition;
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        isAnimating = false;
    }

    private IEnumerator HidePanel()
    {
        isAnimating = true;
        canvasGroup.interactable = false;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            float eased = t * t * t; // Ease in cubic

            optionRectTransform.anchoredPosition = Vector2.LerpUnclamped(showPosition, hidePosition, eased);
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

            yield return null;
        }

        optionRectTransform.anchoredPosition = hidePosition;
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        isOpen = false;
        isAnimating = false;
    }

    private void LoadCurrentValues()
    {
        if (SoundManager.Instance == null) return;

        musicSlider.value = SoundManager.Instance.MusicVolume;
        sfxSlider.value = SoundManager.Instance.SFXVolume;

        UpdateMusicText(musicSlider.value);
        UpdateSFXText(sfxSlider.value);
    }

    public void OnMusicSliderChanged(float value)
    {
        SoundManager.Instance?.SetMusicVolume(value);
        UpdateMusicText(value);
    }

    public void OnSFXSliderChanged(float value)
    {
        SoundManager.Instance?.SetSFXVolume(value);
        UpdateSFXText(value);
    }

    private void UpdateMusicText(float value)
    {
        musicValueText.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    private void UpdateSFXText(float value)
    {
        sfxValueText.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    public void OnResetData()
    {
        OpenResetConfirmation();
    }

    public void OpenResetConfirmation()
    {
        if (isAnimating || resetConfirmCanvasGroup == null)
        {
            if (resetConfirmCanvasGroup == null)
                ConfirmResetData();
            return;
        }

        isResetPopupOpen = true;
        SetResetPopupVisible(true);
    }

    public void CloseResetConfirmation()
    {
        isResetPopupOpen = false;
        SetResetPopupVisible(false);
    }

    public void ConfirmResetData()
    {
        if (MapManager.Instance != null)
        {
            MapManager.Instance.ResetSaveData();
        }
        else
        {
            SaveSystem.DeleteSave();
            SaveSystem.DeleteArchiveSave();
            SaveSystem.DeleteAllRegisteredFlags();
            GameManager.Instance?.Data.ResetArchiveProgress(saveAfterReset: false);
            Debug.Log("Save data direset dari OptionUI tanpa MapManager.");
        }

        CloseResetConfirmation();
    }

    private void SetResetPopupVisible(bool visible)
    {
        if (resetConfirmCanvasGroup == null) return;

        resetConfirmCanvasGroup.alpha = visible ? 1f : 0f;
        resetConfirmCanvasGroup.interactable = visible;
        resetConfirmCanvasGroup.blocksRaycasts = visible;
    }
}
