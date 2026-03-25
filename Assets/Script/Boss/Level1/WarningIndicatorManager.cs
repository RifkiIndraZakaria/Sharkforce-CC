using UnityEngine;
using System.Collections.Generic;

public class WarningIndicatorManager : MonoBehaviour
{
    public static WarningIndicatorManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private GameObject warningPrefab; // prefab triangle
    [SerializeField] private Canvas warningCanvas; // canvas overlay

    [Header("Warna")]
    [SerializeField] private Color rocketColor = new Color(1f, 0.3f, 0.1f);
    [SerializeField] private Color shockwaveColor = new Color(1f, 0.8f, 0f);

    private List<WarningIndicator> activeWarnings =
        new List<WarningIndicator>();

    private void Awake()
    {
        Instance = this;
    }

    // Tampilkan warning ke arah transform tertentu
    public WarningIndicator ShowWarning(Transform target,
                                        Color color)
    {
        if (warningPrefab == null || warningCanvas == null)
            return null;

        GameObject obj = Instantiate(warningPrefab,
                         warningCanvas.transform);
        WarningIndicator indicator =
            obj.GetComponent<WarningIndicator>();

        if (indicator != null)
        {
            indicator.Initialize(target, color);
            activeWarnings.Add(indicator);
        }

        return indicator;
    }

    // Tampilkan warning ke arah posisi world
    public WarningIndicator ShowWarningAtPosition(
        Vector3 worldPos, Color color)
    {
        if (warningPrefab == null || warningCanvas == null)
            return null;

        GameObject obj = Instantiate(warningPrefab,
                         warningCanvas.transform);
        WarningIndicator indicator =
            obj.GetComponent<WarningIndicator>();

        if (indicator != null)
        {
            indicator.InitializeAtPosition(worldPos, color);
            activeWarnings.Add(indicator);
        }

        return indicator;
    }

    public void HideWarning(WarningIndicator indicator)
    {
        if (indicator == null) return;
        activeWarnings.Remove(indicator);
        indicator.Hide();
    }

    public void HideAllWarnings()
    {
        foreach (var w in activeWarnings)
            if (w != null) w.Hide();
        activeWarnings.Clear();
    }
}