using UnityEngine;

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
}
