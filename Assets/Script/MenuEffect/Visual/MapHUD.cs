using UnityEngine;
using TMPro;

public class MapHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text trashText;
    [SerializeField] private MapData mapData;

    private void Start()
    {
        UpdateTrashCount();
    }

    public void UpdateTrashCount()
    {
        int total = mapData.progressData.totalTrashCollected;
        trashText.text = $"Trash: {total:D5}";
    }
}