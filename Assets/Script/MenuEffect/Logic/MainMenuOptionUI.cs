using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuOptionUI : MonoBehaviour
{
    [Header("Music")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValueText;

    [Header("SFX")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValueText;

    [Header("Back")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private void Start()
    {
        LoadCurrentValues();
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
}
