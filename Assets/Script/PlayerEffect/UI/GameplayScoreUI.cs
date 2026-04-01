using TMPro;
using UnityEngine;

public class GameplayScoreUI : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private string scorePrefix = "Score: ";
    [SerializeField] private string coinPrefix = "Coin: ";

    private GameData gameData;
    private bool isBound;
    private int lastScore = int.MinValue;
    private int lastCoin = int.MinValue;

    private void OnEnable()
    {
        TryBind();
        RefreshImmediately();
    }

    private void Update()
    {
        if (!isBound)
        {
            TryBind();
            RefreshImmediately();
            return;
        }

        if (gameData != null && (gameData.totalScore != lastScore || gameData.coin != lastCoin))
            HandleScoreChanged(gameData.totalScore, gameData.coin);
    }

    private void OnDisable()
    {
        if (isBound && gameData != null)
            gameData.OnScoreChanged -= HandleScoreChanged;

        isBound = false;
        gameData = null;
    }

    private void HandleScoreChanged(int score, int coin)
    {
        lastScore = score;
        lastCoin = coin;

        if (scoreText != null)
            scoreText.text = scorePrefix + score;

        if (coinText != null)
            coinText.text = coinPrefix + coin;
    }

    private void RefreshImmediately()
    {
        if (GameManager.Instance?.Data == null)
        {
            HandleScoreChanged(0, 0);
            return;
        }

        HandleScoreChanged(GameManager.Instance.Data.totalScore, GameManager.Instance.Data.coin);
    }

    private void TryBind()
    {
        if (isBound) return;

        gameData = GameManager.Instance?.Data;
        if (gameData == null) return;

        gameData.OnScoreChanged += HandleScoreChanged;
        isBound = true;
    }
}
