using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeUI : MonoBehaviour
{
    [System.Serializable]
    private class UpgradeOption
    {
        public string label;
        public MapProgressData.UpgradeType type;
        public Button selectButton;
        public Button plusButton;
        public TMP_Text costText;
        public TMP_Text currentValueText;
        public TMP_Text nextValueText;
        public Image[] levelBars;
        public int[] levelCosts;
        public Sprite previewSprite;
    }

    [Header("Data")]
    [SerializeField] private MapData mapData;

    [Header("Header UI")]
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private string coinPrefix = "Coin: ";

    [Header("Robot Preview")]
    [SerializeField] private Image robotPreviewImage;
    [SerializeField] private Sprite defaultRobotSprite;

    [Header("Option Colors")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.93f, 0.25f);
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color filledBarColor = new Color(1f, 0.93f, 0.25f);
    [SerializeField] private Color emptyBarColor = new Color(0.85f, 0.85f, 0.85f);

    [Header("Options")]
    [SerializeField] private UpgradeOption[] options;

    [Header("Scene")]
    [SerializeField] private string backScene = "Map";

    [Header("Stat Preview")]
    [SerializeField] private int baseDashDamage = 1;
    [SerializeField] private int dashDamagePerLevel = 1;
    [SerializeField] private float baseMoveSpeed = 6f;
    [SerializeField] private float speedPerLevel = 0.75f;
    [SerializeField] private float baseHealth = 120f;
    [SerializeField] private float healthPerLevel = 20f;

    [Header("Audio (SFX)")]
    [SerializeField] private AudioClip selectSFX;
    [SerializeField] private AudioClip upgradeSuccessSFX;
    [SerializeField] private AudioClip errorSFX; // Opsional: saat koin kurang atau level mentok

    private MapProgressData progress;
    private UpgradeOption selectedOption;

    private void Start()
    {
        if (mapData == null || mapData.progressData == null)
        {
            Debug.LogError("[UpgradeUI] MapData atau progressData belum di-assign.");
            enabled = false;
            return;
        }

        progress = mapData.progressData;
        SaveSystem.LoadProgress(progress);

        BindButtons();

        if (options != null && options.Length > 0)
            SelectOption(options[0]);

        RefreshAll();
    }

    private void BindButtons()
    {
        if (options == null) return;

        foreach (UpgradeOption option in options)
        {
            if (option == null) continue;

            UpgradeOption capturedOption = option;
            option.selectButton?.onClick.AddListener(() => OnSelectOption(capturedOption.type));
            option.plusButton?.onClick.AddListener(() => OnUpgradeOption(capturedOption.type));
        }
    }

    public void OnSelectOption(MapProgressData.UpgradeType type)
    {
        UpgradeOption option = FindOption(type);
        if (option == null) return;

        if (selectSFX != null)
            SoundManager.Instance?.PlaySFX(selectSFX);

        SelectOption(option);
        RefreshAll();
    }

    public void OnUpgradeOption(MapProgressData.UpgradeType type)
    {
        UpgradeOption option = FindOption(type);
        if (option == null || progress == null) return;

        int currentLevel = progress.GetUpgradeLevel(type);
        int cost = GetCurrentCost(option, currentLevel);

        // --- CEK GAGAL UPGRADE (Level Max atau Koin Kurang) ---
        if (currentLevel >= GetMaxLevel(option) || progress.totalCoin < cost)
        {
            if (errorSFX != null)
                SoundManager.Instance?.PlaySFX(errorSFX);
            return;
        }

        // --- TAMBAHAN KODE SFX BERHASIL ---
        if (upgradeSuccessSFX != null)
            SoundManager.Instance?.PlaySFX(upgradeSuccessSFX);
        // ----------------------------------

        progress.totalCoin -= cost;
        progress.SetUpgradeLevel(type, currentLevel + 1);
        SaveSystem.SaveProgress(progress);

        SelectOption(option);
        RefreshAll();
    }

    public void OnBack()
    {
        Transition.Instance?.TransitionToScene(backScene);
    }

    private void SelectOption(UpgradeOption option)
    {
        selectedOption = option;

        if (robotPreviewImage != null)
            robotPreviewImage.sprite = option != null && option.previewSprite != null
                ? option.previewSprite
                : defaultRobotSprite;
    }

    private void RefreshAll()
    {
        UpdateCoinText();

        if (options == null) return;

        foreach (UpgradeOption option in options)
        {
            if (option == null) continue;
            RefreshOption(option);
        }
    }

    private void RefreshOption(UpgradeOption option)
    {
        int currentLevel = progress.GetUpgradeLevel(option.type);
        int maxLevel = GetMaxLevel(option);
        bool isSelected = option == selectedOption;
        bool canUpgrade = currentLevel < maxLevel;
        int currentCost = GetCurrentCost(option, currentLevel);

        if (option.selectButton != null && option.selectButton.image != null)
            option.selectButton.image.color = isSelected ? selectedColor : normalColor;

        if (option.plusButton != null)
            option.plusButton.interactable = canUpgrade && progress.totalCoin >= currentCost;

        if (option.costText != null)
            option.costText.text = canUpgrade ? currentCost.ToString() : "MAX";

        if (option.currentValueText != null)
            option.currentValueText.text = GetCurrentValueText(option.type, currentLevel);

        if (option.nextValueText != null)
            option.nextValueText.text = canUpgrade
                ? GetNextValueText(option.type, currentLevel + 1)
                : "Next: MAX";

        if (option.levelBars == null) return;

        for (int i = 0; i < option.levelBars.Length; i++)
        {
            if (option.levelBars[i] == null) continue;
            option.levelBars[i].color = i < currentLevel ? filledBarColor : emptyBarColor;
        }
    }

    private void UpdateCoinText()
    {
        if (coinText == null || progress == null) return;
        coinText.text = coinPrefix + progress.totalCoin.ToString("D5");
    }

    private UpgradeOption FindOption(MapProgressData.UpgradeType type)
    {
        if (options == null) return null;

        foreach (UpgradeOption option in options)
        {
            if (option != null && option.type == type)
                return option;
        }

        return null;
    }

    private int GetMaxLevel(UpgradeOption option)
    {
        return option != null && option.levelBars != null
            ? option.levelBars.Length
            : 0;
    }

    private int GetCurrentCost(UpgradeOption option, int currentLevel)
    {
        if (option == null || option.levelCosts == null || option.levelCosts.Length == 0)
            return 0;

        int index = Mathf.Clamp(currentLevel, 0, option.levelCosts.Length - 1);
        return Mathf.Max(0, option.levelCosts[index]);
    }

    private string GetCurrentValueText(MapProgressData.UpgradeType type, int level)
    {
        return type switch
        {
            MapProgressData.UpgradeType.Attack => $"ATK: {baseDashDamage + (level * dashDamagePerLevel)}",
            MapProgressData.UpgradeType.Speed => $"SPD: {(baseMoveSpeed + (level * speedPerLevel)):0.##}",
            MapProgressData.UpgradeType.Durability => $"HP: {baseHealth + (level * healthPerLevel):0}",
            _ => string.Empty
        };
    }

    private string GetNextValueText(MapProgressData.UpgradeType type, int nextLevel)
    {
        return type switch
        {
            MapProgressData.UpgradeType.Attack => $"Next: {baseDashDamage + (nextLevel * dashDamagePerLevel)}",
            MapProgressData.UpgradeType.Speed => $"Next: {(baseMoveSpeed + (nextLevel * speedPerLevel)):0.##}",
            MapProgressData.UpgradeType.Durability => $"Next: {baseHealth + (nextLevel * healthPerLevel):0}",
            _ => string.Empty
        };
    }
}
