using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LevelNode : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private Image nodeImage;
    [SerializeField] private Image lockIcon;
    [SerializeField] private TMP_Text levelNameText;
    [SerializeField] private TMP_Text bestScoreText;
    [SerializeField] private GameObject pulseEffect;  // animasi berkedip
    [SerializeField] private LevelData levelDataAsset;

    [Header("Sprites")]
    [SerializeField] private Sprite unlockedSprite;
    [SerializeField] private Sprite lockedSprite;
    [SerializeField] private Sprite completedSprite;

    [Header("Warna")]
    [SerializeField] private Color unlockedColor = Color.white;
    [SerializeField] private Color lockedColor = new Color(0.4f, 0.4f, 0.4f);
    [SerializeField] private Color completedColor = new Color(1f, 0.85f, 0.2f);

    [Header("Boss")]
    [SerializeField] private GameObject bossIndicator;      // diamond kuning
    [SerializeField] private Sprite bossNodeSprite;     // sprite node boss
    [SerializeField] private Sprite finalBossSprite;    // sprite node final boss
    [SerializeField] private Color bossColor = new Color(1f, 0.85f, 0.2f);

    private LevelData levelData;
    private Coroutine pulseCoroutine;

    private void Start()
    {
        // Setup diri sendiri saat scene dimuat
        if (levelDataAsset != null && MapManager.Instance != null)
        {
            Setup(levelDataAsset, MapManager.Instance.Progress);
            //Debug.Log("Setup selesai: " + levelDataAsset.levelName);
        }
        else
        {
            Debug.LogWarning("LevelData atau MapManager null di: "
                             + gameObject.name);
        }
    }

    public void Setup(LevelData data, MapProgressData progress)
    {
        //Debug.Log("LevelNode Start: " + gameObject.name);

        levelData = data;
        levelNameText.text = data.levelName;

        bool unlocked = progress.IsUnlocked(data);
        bool completed = progress.IsCompleted(data);
        int score = progress.GetBestScore(data);

        UpdateVisual(unlocked, completed, score);

        button.interactable = unlocked;
        button.onClick.RemoveAllListeners();
        // Di LevelNode.Setup()
        button.onClick.AddListener(() =>
        {
            //Debug.Log("BUTTON CLICKED: " + levelDataAsset.levelName);
            LevelInfoPanel.Instance?.Show(levelData,
                MapManager.Instance.Progress);
        });
    }

    private void UpdateVisual(bool unlocked, bool completed, int score)
    {
        // Sembunyikan boss indicator dulu
        if (bossIndicator != null)
            bossIndicator.SetActive(false);

        // Set sprite berdasarkan tipe level DULU
        switch (levelData.levelType)
        {
            case LevelType.Boss:
                nodeImage.sprite = bossNodeSprite;
                if (bossIndicator != null)
                    bossIndicator.SetActive(unlocked); // hanya tampil saat unlocked
                break;
            case LevelType.FinalBoss:
                nodeImage.sprite = finalBossSprite;
                if (bossIndicator != null)
                    bossIndicator.SetActive(unlocked);
                break;
            default:
                // Normal level — sprite berdasarkan status
                if (completed)
                    nodeImage.sprite = completedSprite;
                else if (unlocked)
                    nodeImage.sprite = unlockedSprite;
                else
                    nodeImage.sprite = lockedSprite;
                break;
        }

        // Warna dan status tetap sama untuk semua tipe
        if (completed)
        {
            nodeImage.color = completedColor;
            lockIcon.gameObject.SetActive(false);
            bestScoreText.text = score.ToString("N0");
            StartPulse();
        }
        else if (unlocked)
        {
            nodeImage.color = unlockedColor;
            lockIcon.gameObject.SetActive(false);
            bestScoreText.text = "";
            StartPulse();
        }
        else
        {
            nodeImage.color = lockedColor;
            lockIcon.gameObject.SetActive(true);
            bestScoreText.text = "";
            StopPulse();
        }
    }

    private void StartPulse()
    {
        if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
        pulseEffect.SetActive(true);
        pulseCoroutine = StartCoroutine(PulseAnimation());
    }

    private void StopPulse()
    {
        if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
        pulseEffect.SetActive(false);
    }

    private IEnumerator PulseAnimation()
    {
        Vector3 originalScale = pulseEffect.transform.localScale;

        while (true)
        {
            // Scale naik
            float elapsed = 0f;
            while (elapsed < 0.8f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.8f;
                float s = Mathf.Lerp(0.9f, 1.1f, t);
                pulseEffect.transform.localScale = originalScale * s;
                yield return null;
            }

            // Scale turun
            elapsed = 0f;
            while (elapsed < 0.8f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.8f;
                float s = Mathf.Lerp(1.1f, 0.9f, t);
                pulseEffect.transform.localScale = originalScale * s;
                yield return null;
            }
        }
    }

    // Dipanggil saat level baru di-unlock — animasi garis
    public void PlayUnlockAnimation()
    {
        StartCoroutine(UnlockEffect());
    }

    private IEnumerator UnlockEffect()
    {
        // Flash putih
        Color original = nodeImage.color;
        for (int i = 0; i < 3; i++)
        {
            nodeImage.color = Color.white;
            yield return new WaitForSeconds(0.1f);
            nodeImage.color = original;
            yield return new WaitForSeconds(0.1f);
        }
    }

    public void RefreshVisual(MapProgressData progress)
    {
        if (levelData == null) return;

        bool unlocked = progress.IsUnlocked(levelData);
        bool completed = progress.IsCompleted(levelData);
        int score = progress.GetBestScore(levelData);

        UpdateVisual(unlocked, completed, score);
        button.interactable = unlocked;
    }
}