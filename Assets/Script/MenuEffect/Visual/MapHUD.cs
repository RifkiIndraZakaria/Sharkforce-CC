using UnityEngine;
using TMPro;

public class MapHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private MapData mapData;

    private void Start()
    {
        UpdateCoinCount();
    }

    public void UpdateCoinCount()
    {
        // Baca coin dari GameManager
        int coin = GameManager.Instance?.Data.coin ?? 0;
        coinText.text = $"Coin: {coin:D5}";
    }
}