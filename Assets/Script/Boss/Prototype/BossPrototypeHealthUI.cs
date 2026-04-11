using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossPrototypeHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossPrototypeController boss;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text bossNameText;

    [Header("Display")]
    [SerializeField] private string bossDisplayName = "Prototype Boss";
    [SerializeField] private bool hideWhenBossDies = true;
    [SerializeField] private bool autoShowOnStart = true;
    [SerializeField] private float lerpSpeed = 6f;

    private float currentFill = 1f;
    private float targetFill = 1f;

    private void OnEnable()
    {
        if (boss != null)
        {
            boss.onHealthChanged.AddListener(UpdateHealthImmediate);
            boss.onDeath.AddListener(HandleBossDeath);
            UpdateHealthImmediate(boss.HealthPercent);
        }
    }

    private void Start()
    {
        if (bossNameText != null)
            bossNameText.text = bossDisplayName;

        if (canvasGroup != null)
            canvasGroup.alpha = autoShowOnStart ? 1f : 0f;

        if (boss != null)
            UpdateHealthImmediate(boss.HealthPercent);
        else
            UpdateHealthImmediate(1f);
    }

    private void OnDisable()
    {
        if (boss == null)
            return;

        boss.onHealthChanged.RemoveListener(UpdateHealthImmediate);
        boss.onDeath.RemoveListener(HandleBossDeath);
    }

    private void Update()
    {
        currentFill = Mathf.Lerp(currentFill, targetFill, Time.deltaTime * lerpSpeed);

        if (fillImage != null)
            fillImage.fillAmount = currentFill;
    }

    public void SetBoss(BossPrototypeController targetBoss)
    {
        if (boss == targetBoss)
            return;

        if (boss != null)
        {
            boss.onHealthChanged.RemoveListener(UpdateHealthImmediate);
            boss.onDeath.RemoveListener(HandleBossDeath);
        }

        boss = targetBoss;

        if (boss != null && isActiveAndEnabled)
        {
            boss.onHealthChanged.AddListener(UpdateHealthImmediate);
            boss.onDeath.AddListener(HandleBossDeath);
            UpdateHealthImmediate(boss.HealthPercent);
        }
    }

    public void Show()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    public void Hide()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    private void UpdateHealthImmediate(float healthPercent)
    {
        targetFill = Mathf.Clamp01(healthPercent);

        if (fillImage != null && !Application.isPlaying)
            fillImage.fillAmount = targetFill;

        if (boss != null && hpText != null)
            hpText.text = $"{Mathf.CeilToInt(boss.CurrentHealth)} / {Mathf.CeilToInt(boss.MaxHealth)}";
    }

    private void HandleBossDeath()
    {
        UpdateHealthImmediate(0f);

        if (hideWhenBossDies)
            Hide();
    }
}
