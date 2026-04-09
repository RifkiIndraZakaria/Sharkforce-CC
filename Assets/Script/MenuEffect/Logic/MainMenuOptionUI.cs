using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuOptionUI : MonoBehaviour
{
    [Header("Game Data References")]
    [SerializeField] private MapProgressData mapProgressData;

    [Header("Music")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValueText;

    [Header("SFX")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValueText;

    [Header("Display")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown aspectRatioDropdown; // BARU: Aspect ratio dropdown
    [SerializeField] private Toggle fullscreenToggle;

    [Header("Back")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Reset Confirmation")]
    [SerializeField] private CanvasGroup resetConfirmCanvasGroup;
    [SerializeField] private Button resetConfirmButton;
    [SerializeField] private Button resetCancelButton;

    private bool isResetPopupOpen = false;

    private void Awake()
    {
        SetResetPopupVisible(false);
    }

    private void Start()
    {
        LoadCurrentValues();

        if (resetConfirmButton != null)
            resetConfirmButton.onClick.AddListener(ConfirmResetData);

        if (resetCancelButton != null)
            resetCancelButton.onClick.AddListener(CloseResetConfirmation);

        // BARU: Setup aspect ratio dropdown listener
        if (aspectRatioDropdown != null)
            aspectRatioDropdown.onValueChanged.AddListener(OnAspectRatioChanged);
    }

    private void LoadCurrentValues()
    {
        if (SoundManager.Instance != null)
        {
            musicSlider.value = SoundManager.Instance.MusicVolume;
            sfxSlider.value = SoundManager.Instance.SFXVolume;

            UpdateMusicText(musicSlider.value);
            UpdateSFXText(sfxSlider.value);
        }

        if (DisplaySettingsManager.Instance != null)
        {
            // FIX: Hapus pemanggilan DisplaySettingsManager.Instance.Refresh(); di sini juga
            LoadDisplayValues();
        }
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

    public void OnResolutionChanged(int index)
    {
        DisplaySettingsManager.Instance?.SetResolution(index);

        // FIX BUG 3: Update visual dropdown Aspect Ratio agar cocok dengan resolusi baru
        if (aspectRatioDropdown != null && DisplaySettingsManager.Instance != null)
        {
            string[] availableAspectRatios = DisplaySettingsManager.Instance.GetAvailableAspectRatios();
            int arIndex = System.Array.IndexOf(availableAspectRatios, DisplaySettingsManager.Instance.CurrentAspectRatio);

            if (arIndex >= 0)
            {
                aspectRatioDropdown.SetValueWithoutNotify(arIndex);
                aspectRatioDropdown.RefreshShownValue();
            }
        }
    }

    // BARU: Handler untuk aspect ratio changes
    public void OnAspectRatioChanged(int index)
    {
        if (DisplaySettingsManager.Instance == null || aspectRatioDropdown == null)
            return;

        string selectedAspectRatio = aspectRatioDropdown.options[index].text;
        DisplaySettingsManager.Instance.SetAspectRatio(selectedAspectRatio);

        // FIX BUG 3: Update visual dropdown Resolusi agar melompat ke resolusi terbaik dari aspect ratio ini
        if (resolutionDropdown != null)
        {
            resolutionDropdown.SetValueWithoutNotify(DisplaySettingsManager.Instance.CurrentResolutionIndex);
            resolutionDropdown.RefreshShownValue();
        }
    }

    public void OnFullscreenChanged(bool isFullscreen)
    {
        DisplaySettingsManager.Instance?.SetFullscreen(isFullscreen);
    }

    private void UpdateMusicText(float value)
    {
        musicValueText.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    private void UpdateSFXText(float value)
    {
        sfxValueText.text = $"{Mathf.RoundToInt(value * 100)}%";
    }

    private void LoadDisplayValues()
    {
        if (resolutionDropdown != null)
        {
            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(new System.Collections.Generic.List<string>(DisplaySettingsManager.Instance.ResolutionOptions));
            resolutionDropdown.SetValueWithoutNotify(DisplaySettingsManager.Instance.CurrentResolutionIndex);
            resolutionDropdown.RefreshShownValue();
        }

        // BARU: Load aspect ratio options
        if (aspectRatioDropdown != null)
        {
            string[] availableAspectRatios = DisplaySettingsManager.Instance.GetAvailableAspectRatios();
            aspectRatioDropdown.ClearOptions();
            aspectRatioDropdown.AddOptions(new System.Collections.Generic.List<string>(availableAspectRatios));

            // Set ke aspect ratio yang sedang aktif
            int currentAspectRatioIndex = System.Array.IndexOf(availableAspectRatios, DisplaySettingsManager.Instance.CurrentAspectRatio);
            aspectRatioDropdown.SetValueWithoutNotify(currentAspectRatioIndex >= 0 ? currentAspectRatioIndex : 0);
            aspectRatioDropdown.RefreshShownValue();
        }

        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(DisplaySettingsManager.Instance.IsFullscreen);
    }

    public void OnBack()
    {
        GameManager.Instance?.LoadScene(mainMenuScene);
    }

    public void OnResetData()
    {
        OpenResetConfirmation();
    }

    public void OpenResetConfirmation()
    {
        if (resetConfirmCanvasGroup == null)
        {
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

            if (mapProgressData != null)
            {
                mapProgressData.ResetProgress();
                mapProgressData.Initialize();
            }

            Debug.Log("Save data dan Memory direset dari MainMenuOptionUI tanpa MapManager.");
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