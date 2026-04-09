using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ObjectiveEntryUI — Satu baris objective di panel UI.
/// Diperbarui dengan method UpdateProgressText() untuk tipe
/// objective yang formatnya bukan "X / Y" biasa (misal SurviveTime).
/// Runtime progress diambil dari ObjectiveRuntimeState, bukan asset ObjectiveData.
/// </summary>
public class ObjectiveEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Image checkmark;
    [SerializeField] private Image background;
    [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.5f);
    [SerializeField] private Color completedColor = new Color(0.1f, 0.4f, 0.1f, 0.7f);

    public ObjectiveRuntimeState Objective { get; private set; }

    public void Setup(ObjectiveRuntimeState objective)
    {
        Objective = objective;
        ObjectiveData data = objective.Definition;
        descriptionText.text = data.objectiveDescription;

        // Format teks awal sesuai tipe
        if (data.objectiveType == TutorialObjectiveType.SurviveTime)
            progressText.text = $"0 / {Mathf.RoundToInt(data.surviveSeconds)} detik";
        else
            progressText.text = $"0 / {objective.RequiredCount}";

        background.color = normalColor;

        if (checkmark != null)
            checkmark.gameObject.SetActive(false);
    }

    /// <summary>Update progress count biasa (X / Y).</summary>
    public void UpdateProgress(int current, int required)
    {
        progressText.text = $"{current} / {required}";
    }

    /// <summary>
    /// Update progress dengan teks custom.
    /// Dipakai oleh SurviveTime ("5 / 10 detik") dan tipe lain
    /// yang formatnya tidak standar.
    /// </summary>
    public void UpdateProgressText(string text)
    {
        progressText.text = text;
    }

    public void SetCompleted()
    {
        // TAMBAHKAN BARIS INI: Batalkan jika UI ini atau background-nya sudah terhapus
        if (this == null || background == null || progressText == null) return;

        progressText.text = "Selesai!";
        background.color = completedColor;

        if (checkmark != null)
            checkmark.gameObject.SetActive(true);

        if (descriptionText != null)
            descriptionText.fontStyle = FontStyles.Strikethrough;
    }
}
