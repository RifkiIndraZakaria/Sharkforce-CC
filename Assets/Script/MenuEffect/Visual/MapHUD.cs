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
        // 1. Pastikan MapManager tersedia
        if (MapManager.Instance != null && MapManager.Instance.Progress != null)
        {
            // 2. Ambil koin dari Progress Data (Persistent), bukan Session Data
            int persistentCoin = MapManager.Instance.Progress.totalCoin;

            // 3. Update teks dengan format 5 digit (contoh: 00150)
            if (coinText != null)
            {
                coinText.text = $"Coin: {persistentCoin:D5}";
            }
        }
        else
        {
            // Fallback jika MapManager tidak ditemukan (misal di scene lain)
            coinText.text = "Coin: 00000";
        }
    }
}