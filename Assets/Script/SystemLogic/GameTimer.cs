using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text timerText;

    [Header("Tampilan")]
    [SerializeField] private Color colorNormal = Color.white;
    [SerializeField] private Color colorLow = new Color(1f, 0.3f, 0.3f);
    //[SerializeField] private float lowTimeThreshold = 30f; // detik

    private void Update()
    {
        if (GameManager.Instance == null)
        {
            timerText.text = "00:00";
            Debug.LogWarning("GameManager tidak ditemukan!");
            return;
        }

        float lifeTime = GameManager.Instance.Data.lifeTime;
        UpdateDisplay(lifeTime);
    }

    private void UpdateDisplay(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);

        timerText.text = $"{minutes:00}:{seconds:00}";
        timerText.color = colorNormal;
    }
}
