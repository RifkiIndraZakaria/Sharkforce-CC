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
    [SerializeField] private GameObject pulseEffect;
    [SerializeField] private LevelData levelDataAsset;
    [SerializeField] private SceneRouteByFlag sceneRouteByFlag;

    [Header("Sprites")]
    [SerializeField] private Sprite unlockedSprite;
    [SerializeField] private Sprite lockedSprite;
    [SerializeField] private Sprite completedSprite;

    [Header("Warna")]
    [SerializeField] private Color unlockedColor = Color.white;
    [SerializeField] private Color lockedColor = new Color(0.4f, 0.4f, 0.4f);
    [SerializeField] private Color completedColor = new Color(1f, 0.85f, 0.2f);

    [Header("Environment Decor (Boss Image)")]
    [SerializeField] private CanvasGroup environmentDecorGroup; // Tarik objek Boss dari DecorLayer ke sini
    [SerializeField] private float decorFadeDuration = 0.5f;

    [Header("Boss")]
    [SerializeField] private GameObject bossIndicator;
    [SerializeField] private Sprite bossNodeSprite;
    [SerializeField] private Sprite finalBossSprite;
    [SerializeField] private Color bossColor = new Color(1f, 0.85f, 0.2f);

    private LevelData levelData;
    private Coroutine pulseCoroutine;
    private Coroutine revealCoroutine;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Vector3 nodeBaseScale;

    public LevelData Data => levelDataAsset != null ? levelDataAsset : levelData;
    public RectTransform RectTransform => GetOrCacheRectTransform();

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
        nodeBaseScale = rectTransform != null
            ? rectTransform.localScale
            : transform.localScale;
        if (sceneRouteByFlag == null)
            sceneRouteByFlag = GetComponent<SceneRouteByFlag>();
        EnsureLevelData();
    }

    //private void Start()
    //{
    //    if (Data != null && MapManager.Instance != null)
    //    {
    //        Setup(Data, MapManager.Instance.Progress);
    //    }
    //    else
    //    {
    //        Debug.LogWarning("LevelData atau MapManager null di: " + gameObject.name);
    //    }
    //}

    public void Setup(LevelData data, MapProgressData progress)
    {
        levelData = data;
        levelNameText.text = data.levelName;

        bool unlocked = progress.IsUnlocked(data);
        bool completed = progress.IsCompleted(data);
        int score = progress.GetBestScore(data);

        UpdateVisual(unlocked, completed, score, false);

        button.interactable = unlocked;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            // Mengirim 'this' (objek LevelNode ini) alih-alih hanya levelData
            LevelInfoPanel.Instance?.Show(this, MapManager.Instance.Progress);
        });
    }

    private void UpdateVisual(bool unlocked, bool completed, int score, bool forceHidden)
    {
        if (!EnsureLevelData())
            return;

        bool shouldHide = forceHidden ||
                          (!unlocked && !completed && levelData.requiredLevel != null);

        if (shouldHide)
        {
            StopPulse();
            ApplyVisibility(false, false);
            if (environmentDecorGroup != null) environmentDecorGroup.alpha = 0f;
            return;
        }

        ApplyVisibility(true, unlocked);

        if (environmentDecorGroup != null)
        {
            environmentDecorGroup.alpha = unlocked || completed ? 1f : 0f;
        }

        if (bossIndicator != null)
            bossIndicator.SetActive(false);

        switch (levelData.levelType)
        {
            case LevelType.Boss:
                nodeImage.sprite = bossNodeSprite;
                if (bossIndicator != null)
                    bossIndicator.SetActive(unlocked);
                break;
            case LevelType.FinalBoss:
                nodeImage.sprite = finalBossSprite;
                if (bossIndicator != null)
                    bossIndicator.SetActive(unlocked);
                break;
            default:
                if (completed)
                    nodeImage.sprite = completedSprite;
                else if (unlocked)
                    nodeImage.sprite = unlockedSprite;
                else
                    nodeImage.sprite = lockedSprite;
                break;
        }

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
            float elapsed = 0f;
            while (elapsed < 0.8f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.8f;
                float s = Mathf.Lerp(0.9f, 1.1f, t);
                pulseEffect.transform.localScale = originalScale * s;
                yield return null;
            }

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

    public void PrepareForUnlockReveal()
    {
        StopPulse();
        ApplyVisibility(false, false);
        if (environmentDecorGroup != null) environmentDecorGroup.alpha = 0f;
    }

    public void PlayUnlockAnimation(MapProgressData progress)
    {
        if (revealCoroutine != null)
            StopCoroutine(revealCoroutine);

        RefreshVisual(progress, false);
        revealCoroutine = StartCoroutine(UnlockEffect());
    }

    private IEnumerator UnlockEffect()
    {
        ApplyVisibility(true, true);

        RectTransform currentRect = GetOrCacheRectTransform();
        if (currentRect != null)
            currentRect.localScale = nodeBaseScale * 0.7f;
        else
            transform.localScale = nodeBaseScale * 0.7f;

        float fadeDuration = 0.3f;
        float elapsed = 0f;
        Color original = nodeImage.color;

        // TAMBAHKAN BARIS INI: Paksa alpha menjadi 0 di awal sebelum loop animasi berjalan
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            if (canvasGroup != null)
                canvasGroup.alpha = eased;

            Vector3 scale = Vector3.Lerp(nodeBaseScale * 0.7f, nodeBaseScale, eased);
            if (currentRect != null)
                currentRect.localScale = scale;
            else
                transform.localScale = scale;

            yield return null;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        if (currentRect != null)
            currentRect.localScale = nodeBaseScale;
        else
            transform.localScale = nodeBaseScale;

        if (environmentDecorGroup != null)
        {
            float decorElapsed = 0f;
            while (decorElapsed < decorFadeDuration)
            {
                decorElapsed += Time.deltaTime;
                environmentDecorGroup.alpha = Mathf.Lerp(0f, 1f, decorElapsed / decorFadeDuration);
                yield return null;
            }
            environmentDecorGroup.alpha = 1f;
        }

        for (int i = 0; i < 2; i++)
        {
            nodeImage.color = Color.white;
            yield return new WaitForSeconds(0.08f);
            nodeImage.color = original;
            yield return new WaitForSeconds(0.08f);
        }

        revealCoroutine = null;
    }

    public void RefreshVisual(MapProgressData progress, bool forceHidden = false)
    {
        if (!EnsureLevelData())
            return;

        bool unlocked = progress.IsUnlocked(levelData);
        bool completed = progress.IsCompleted(levelData);
        int score = progress.GetBestScore(levelData);

        UpdateVisual(unlocked, completed, score, forceHidden);
        button.interactable = unlocked && !forceHidden;
    }

    private void ApplyVisibility(bool visible, bool interactable)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible && interactable;
            canvasGroup.blocksRaycasts = visible && interactable;
        }

        if (button != null)
            button.interactable = visible && interactable;
    }

    private bool EnsureLevelData()
    {
        if (levelData == null)
            levelData = levelDataAsset;

        return levelData != null;
    }

    private RectTransform GetOrCacheRectTransform()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (nodeBaseScale == Vector3.zero)
            nodeBaseScale = rectTransform != null ? rectTransform.localScale : transform.localScale;

        return rectTransform;
    }

    public void PlayLevel()
    {
        LevelData targetLevel = Data;
        if (targetLevel == null)
        {
            Debug.LogWarning("LevelNode.PlayLevel gagal: LevelData null.", this);
            return;
        }

        GameManager.Instance?.BeginLevelSession(targetLevel);

        if (sceneRouteByFlag != null)
        {
            sceneRouteByFlag.Route();
            return;
        }

        MapManager.Instance?.LoadLevel(targetLevel);
    }
}
