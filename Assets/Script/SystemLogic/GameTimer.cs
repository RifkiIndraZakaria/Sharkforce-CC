using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text timerText;

    [Header("Tampilan")]
    [SerializeField] private Color colorNormal = Color.white;

    private string lastDisplayedTime = string.Empty;

    private void Update()
    {
        if (timerText == null)
            return;

        if (GameManager.Instance == null)
        {
            SetDisplay("00:00");
            return;
        }

        GameData gameData = GameManager.Instance.Data;
        if (gameData == null)
        {
            SetDisplay("00:00");
            return;
        }

        UpdateDisplay(gameData);
    }

    private void UpdateDisplay(GameData gameData)
    {
        string formattedTime = gameData.GetFormattedLifeTime();
        SetDisplay(formattedTime);
        timerText.color = colorNormal;
    }

    private void SetDisplay(string value)
    {
        if (lastDisplayedTime == value)
            return;

        timerText.text = value;
        lastDisplayedTime = value;
    }
}
