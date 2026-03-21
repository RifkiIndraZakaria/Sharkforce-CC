using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameData gameData;

    public GameData Data => gameData;

    // Enum tipe scene
    public enum SceneType
    {
        MainMenu,
        StoryPrologue,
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
        gameData.trashCollected++;
        gameData.AddScore(10);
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
}
