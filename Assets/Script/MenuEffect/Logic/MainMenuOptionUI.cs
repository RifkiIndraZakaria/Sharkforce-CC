using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuOptionUI : MonoBehaviour
{
    // --- TAMBAHAN: Referensi ke Scriptable Object ---
    [Header("Game Data References")]
    [Tooltip("Masukkan file MapProgressData dari folder Project ke sini")]
    [SerializeField] private MapProgressData mapProgressData;
    // ------------------------------------------------

    [Header("Music")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValueText;

    [Header("SFX")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValueText;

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

            // --- PERBAIKAN PENTING DI SINI ---
            // Bersihkan data yang masih menempel di Memory RAM
            if (mapProgressData != null)
            {
                mapProgressData.ResetProgress();
                mapProgressData.Initialize();
            }
            // ---------------------------------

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