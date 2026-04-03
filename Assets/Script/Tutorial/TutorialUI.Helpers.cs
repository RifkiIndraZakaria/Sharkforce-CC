using UnityEngine;
using UnityEngine.UI;

public partial class TutorialUI
{
    private bool HasObjectiveUiReferences()
    {
        if (objectiveContainer != null && objectiveEntryPrefab != null)
            return true;

        Debug.LogError("objectiveContainer atau objectiveEntryPrefab NULL!");
        return false;
    }

    private void ClearObjectiveEntries()
    {
        foreach (Transform child in objectiveContainer)
            Destroy(child.gameObject);

        objectiveEntries.Clear();
    }

    private void SetCanvasState(CanvasGroup canvasGroup, float alpha, bool isInteractable)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = alpha;
        canvasGroup.interactable = isInteractable;
        canvasGroup.blocksRaycasts = isInteractable;
    }

    public void SetSpotlight(RectTransform target, Vector2 padding)
    {
        EnsureSpotlightOverlay();
        spotlightOverlay?.Show(target, padding);
    }

    public void ClearSpotlight()
    {
        spotlightOverlay?.Hide();
    }

    private void EnsureSpotlightOverlay()
    {
        if (spotlightOverlay != null)
            return;

        // Cari apakah sudah ada di child
        spotlightOverlay = GetComponentInChildren<TutorialSpotlightOverlay>(true);
        if (spotlightOverlay != null)
            return;

        // --- UBAHAN PENTING ---
        // Cari Canvas teratas agar Overlay tidak ikut bergeser bersama Panel
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform rootParent = canvas != null ? canvas.rootCanvas.transform : transform;

        GameObject overlayObject = new GameObject("TutorialSpotlightOverlay",
                                                  typeof(RectTransform),
                                                  typeof(CanvasRenderer),
                                                  typeof(RawImage),
                                                  typeof(TutorialSpotlightOverlay));

        RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();

        // Pasang di luar panel yang bergerak
        overlayRect.SetParent(rootParent, false);

        // Penuhi seluruh layar
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        // Pastikan posisinya berada tepat di BAWAH objek TutorialUI agar tidak menutupi teks tutorial
        if (canvas != null)
        {
            Transform topUI = transform;
            while (topUI.parent != rootParent && topUI.parent != null)
            {
                topUI = topUI.parent;
            }
            overlayRect.SetSiblingIndex(topUI.GetSiblingIndex());
        }
        else
        {
            overlayRect.SetAsFirstSibling();
        }

        spotlightOverlay = overlayObject.GetComponent<TutorialSpotlightOverlay>();
    }
}
