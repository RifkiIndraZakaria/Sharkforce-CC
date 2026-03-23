using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ObjectiveEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Image checkmark;      // centang saat selesai
    [SerializeField] private Image background;
    [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.5f);
    [SerializeField] private Color completedColor = new Color(0.1f, 0.4f, 0.1f, 0.7f);

    public ObjectiveData ObjectiveData { get; private set; }

    public void Setup(ObjectiveData data)
    {
        ObjectiveData = data;
        descriptionText.text = data.objectiveDescription;
        progressText.text = $"0 / {data.requiredCount}";
        background.color = normalColor;

        if (checkmark != null)
            checkmark.gameObject.SetActive(false);
    }

    public void UpdateProgress(int current, int required)
    {
        progressText.text = $"{current} / {required}";
    }

    public void SetCompleted()
    {
        progressText.text = "Selesai!";
        background.color = completedColor;

        if (checkmark != null)
            checkmark.gameObject.SetActive(true);

        // Coret teks
        descriptionText.fontStyle = FontStyles.Strikethrough;
    }
}