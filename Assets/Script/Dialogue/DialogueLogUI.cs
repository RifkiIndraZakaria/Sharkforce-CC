using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class DialogueLogUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Transform logContent;   // ScrollView Content
    [SerializeField] private GameObject logEntryPrefab; // prefab satu baris log
    [SerializeField] private Button closeButton;

    public void SetVisible(bool visible,
        List<(string name, string text, Color color)> history)
    {
        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;

        if (!visible) return;

        // Hapus log lama
        foreach (Transform child in logContent)
            Destroy(child.gameObject);

        // Isi log baru
        foreach (var entry in history)
        {
            GameObject obj = Instantiate(logEntryPrefab, logContent);
            var texts = obj.GetComponentsInChildren<TMP_Text>();

            if (texts.Length >= 2)
            {
                texts[0].text = entry.name;
                texts[0].color = entry.color;
                texts[1].text = entry.text;
            }
        }
    }
}