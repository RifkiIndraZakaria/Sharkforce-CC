using UnityEngine;

public class UpgradeButtonNotifier : MonoBehaviour
{
    [System.Serializable]
    private class UpgradeCostTrack
    {
        public MapProgressData.UpgradeType type;
        public int[] levelCosts;
        public int maxLevel = 5;
    }

    [Header("Data")]
    [SerializeField] private MapData mapData;

    [Header("Notification")]
    [SerializeField] private GameObject redDotNotification;

    [Header("Upgrade Costs")]
    [SerializeField] private UpgradeCostTrack[] upgradeCosts;

    private void OnEnable()
    {
        RefreshNotification();
    }

    private void Start()
    {
        RefreshNotification();
    }

    public void RefreshNotification()
    {
        if (redDotNotification == null)
            return;

        bool shouldShow = false;

        if (mapData != null && mapData.progressData != null)
        {
            SaveSystem.LoadProgress(mapData.progressData);
            MapProgressData progress = mapData.progressData;
            int coin = progress.totalCoin;

            if (upgradeCosts != null)
            {
                foreach (UpgradeCostTrack track in upgradeCosts)
                {
                    if (track == null) continue;

                    int currentLevel = progress.GetUpgradeLevel(track.type);
                    int maxLevel = GetMaxLevel(track);
                    if (currentLevel >= maxLevel) continue;

                    int cost = GetCost(track, currentLevel);
                    if (coin >= cost)
                    {
                        shouldShow = true;
                        break;
                    }
                }
            }
        }

        redDotNotification.SetActive(shouldShow);
    }

    private int GetMaxLevel(UpgradeCostTrack track)
    {
        if (track == null) return 0;
        if (track.levelCosts != null && track.levelCosts.Length > 0)
            return track.levelCosts.Length;

        return Mathf.Max(0, track.maxLevel);
    }

    private int GetCost(UpgradeCostTrack track, int currentLevel)
    {
        if (track == null || track.levelCosts == null || track.levelCosts.Length == 0)
            return int.MaxValue;

        int index = Mathf.Clamp(currentLevel, 0, track.levelCosts.Length - 1);
        return Mathf.Max(0, track.levelCosts[index]);
    }
}
