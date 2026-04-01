using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameData gameData;

    private LevelData currentLevel;
    public LevelData CurrentLevel => currentLevel;

    public GameData Data => gameData;

    // Enum tipe scene
    public enum SceneType
    {
        MainMenu,
        StoryPrologue,
        FirstEncounter,
        Map,
        Archive,
        LevelTutorial,
        Level1,
        Level2,
        Upgrade,
        Option,
        Credit,
    }

    // Config per scene
    [System.Serializable]
    public class SceneConfig
    {
        public string sceneName;
        public SceneType sceneType;
    }

    [SerializeField] private SceneConfig[] sceneConfigs;

    private bool isTracking = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SaveSystem.LoadArchiveProgress(gameData);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Cari config yang sesuai dengan scene yang dimuat
        foreach (var config in sceneConfigs)
        {
            if (config.sceneName != scene.name) continue;

            switch (config.sceneType)
            {
                case SceneType.LevelTutorial:
                    // Reset dan mulai tracking saat masuk scene game
                    StartSession();
                    break;

                case SceneType.Level1:
                    // Reset dan mulai tracking saat masuk scene game
                    StartSession();
                    break;

                case SceneType.Level2:
                    // Reset dan mulai tracking saat masuk scene game
                    StartSession();
                    break;

                case SceneType.MainMenu:
                    // Hentikan tracking saat di main menu
                    isTracking = false;
                    break;

                case SceneType.Archive:
                    // Tidak perlu tracking waktu di archive
                    isTracking = false;
                    break;

                case SceneType.Map:
                    // Hentikan tracking saat game over
                    isTracking = false;
                    break;

                case SceneType.Upgrade:
                    // Hentikan tracking saat game over
                    isTracking = false;
                    break;
                case SceneType.StoryPrologue:
                    // Hentikan tracking saat di main menu
                    isTracking = false;
                    break;
                case SceneType.FirstEncounter:
                    // Hentikan tracking saat di main menu
                    isTracking = false;
                    break;

            }
            return;
        }

        // Kalau scene tidak ada di daftar — log warning
        Debug.LogWarning($"Scene '{scene.name}' tidak ada di SceneConfig GameManager!");
    }

    private void Update()
    {
        if (!isTracking) return;
        gameData.lifeTime += Time.deltaTime;
    }

    public void StartSession()
    {
        gameData.ResetSession();
        isTracking = true;
    }

    public void EndSession(string deathCause)
    {
        isTracking = false;
        gameData.deathCause = deathCause;
    }

    public void AddTrash(string trashName)
    {
        AddTrash(trashName, 10);
    }

    public void AddTrash(string trashName, int scoreReward)
    {
        gameData.trashCollected++;
        gameData.AddScore(scoreReward);
        gameData.DestroyTrash(trashName);
    }

    public void CompleteObjective(int scoreReward)
    {
        gameData.objectiveCompleted++;
        gameData.AddScore(scoreReward);
    }

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // Helper — cek tipe scene saat ini
    public SceneType GetCurrentSceneType()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        foreach (var config in sceneConfigs)
        {
            if (config.sceneName == currentScene)
                return config.sceneType;
        }
        return SceneType.MainMenu; // default
    }

    // Di GameManager.cs
    public void SetCurrentLevel(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("SetCurrentLevel: level null!");
            return;
        }

        Debug.Log($"SetCurrentLevel: {level.levelName}, type: {level.GetType().FullName}");
        currentLevel = level;
    }

    // Dipanggil saat level selesai
    public void CompleteCurrentLevel()
    {

        if (currentLevel == null)
        {
            // Coba cari level berdasarkan scene aktif
            string sceneName = UnityEngine.SceneManagement
                               .SceneManager.GetActiveScene().name;

            // Simpan hasil dengan nama scene sebagai identifier
            SaveLevelResult(sceneName, gameData.totalScore,
                            gameData.trashCollected);

            Debug.Log($"CurrentLevel null, pakai nama scene: {sceneName}");
            return;
        }

        SaveLevelResult(currentLevel.levelName, gameData.totalScore,
                        gameData.trashCollected);
    }

    // Simpan hasil level sementara
    private void SaveLevelResult(string levelName, int score, int trash)
    {
        PlayerPrefs.SetString("LastCompletedLevel", levelName);
        PlayerPrefs.SetInt("LastScore", score);
        PlayerPrefs.SetInt("LastTrash", trash);
        PlayerPrefs.Save();
        Debug.Log($"Hasil level disimpan: {levelName}, score: {score}");
    }
}
