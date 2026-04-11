using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BossPrototypeSceneUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossPrototypeController boss;
    [SerializeField] private Button playButton;
    [SerializeField] private Button resultButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private CanvasGroup resultPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultBodyText;

    [Header("Display")]
    [SerializeField] private string readyTitle = "Boss Prototype";
    [SerializeField] private string readyBody = "Tekan Play untuk mulai test boss prototype.";
    [SerializeField] private string victoryTitle = "Result";
    [SerializeField] private string victoryBody = "Boss prototype berhasil dikalahkan.";
    [SerializeField] private bool showResultOnBossDeath = true;
    [SerializeField] private bool hidePlayButtonAfterStart = true;
    [SerializeField] private bool freezeSceneOnStart = true;
    [SerializeField] private bool freezeSceneOnBossDeath = true;

    private void Awake()
    {
        InitializeReadyState();
    }

    private void OnEnable()
    {
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayPressed);

        if (resultButton != null)
            resultButton.onClick.AddListener(OnResultPressed);

        if (retryButton != null)
            retryButton.onClick.AddListener(OnRetryPressed);

        if (boss != null)
            boss.onDeath.AddListener(HandleBossDeath);
    }

    private void Start()
    {
        if (boss != null && boss.IsDead)
        {
            HandleBossDeath();
            return;
        }

        if (freezeSceneOnStart)
            FreezeScene();
    }

    private void OnDisable()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(OnPlayPressed);

        if (resultButton != null)
            resultButton.onClick.RemoveListener(OnResultPressed);

        if (retryButton != null)
            retryButton.onClick.RemoveListener(OnRetryPressed);

        if (boss != null)
            boss.onDeath.RemoveListener(HandleBossDeath);
    }

    public void OnPlayPressed()
    {
        SetResultText(readyTitle, readyBody);
        SetResultPanelVisible(false);
        SetButtonVisible(retryButton, false);
        SetButtonVisible(resultButton, false);
        ResumeScene();
        boss?.StartAttackLoop();

        if (hidePlayButtonAfterStart && playButton != null)
            playButton.gameObject.SetActive(false);
    }

    public void OnResultPressed()
    {
        bool shouldShow = resultPanel == null || resultPanel.alpha <= 0.01f;
        SetResultPanelVisible(shouldShow);
    }

    public void OnRetryPressed()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void HandleBossDeath()
    {
        SetResultText(victoryTitle, victoryBody);
        boss?.StopAttackLoop();

        if (showResultOnBossDeath)
            SetResultPanelVisible(true);

        if (freezeSceneOnBossDeath)
            FreezeScene();

        SetButtonVisible(resultButton, false);
        SetButtonVisible(playButton, false);
        SetButtonVisible(retryButton, true);
    }

    private void SetResultPanelVisible(bool isVisible)
    {
        if (resultPanel == null)
            return;

        resultPanel.alpha = isVisible ? 1f : 0f;
        resultPanel.interactable = isVisible;
        resultPanel.blocksRaycasts = isVisible;
    }

    private void SetResultText(string title, string body)
    {
        if (resultTitleText != null)
            resultTitleText.text = title;

        if (resultBodyText != null)
            resultBodyText.text = body;
    }

    private void InitializeReadyState()
    {
        SetResultText(readyTitle, readyBody);
        SetResultPanelVisible(false);
        SetButtonVisible(playButton, true);
        SetButtonVisible(resultButton, false);
        SetButtonVisible(retryButton, false);
        boss?.StopAttackLoop();

        if (freezeSceneOnStart)
            FreezeScene();
        else
            ResumeScene();
    }

    private void SetButtonVisible(Button button, bool isVisible)
    {
        if (button != null)
            button.gameObject.SetActive(isVisible);
    }

    private void FreezeScene()
    {
        Time.timeScale = 0f;
    }

    private void ResumeScene()
    {
        Time.timeScale = 1f;
    }
}
