using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameManager : MonoBehaviour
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
        //Debug.Log($"[GameManager] Awake on {name}, instance sekarang: {Instance}");

        //if (Instance != null && Instance != this)
        //{
        //    Debug.LogWarning($"[GameManager] Destroy duplicate: {name}");
        //    Destroy(gameObject);
        //    return;
        //}

        Instance = this;
        DontDestroyOnLoad(gameObject);
        //Debug.Log($"[GameManager] Set Instance: {name}");

        if (GetComponent<CursorStateManager>() == null)
            gameObject.AddComponent<CursorStateManager>();
        if (GetComponent<DisplaySettingsManager>() == null)
            gameObject.AddComponent<DisplaySettingsManager>();
        if (GetComponent<ObjectiveManager>() == null)
            gameObject.AddComponent<ObjectiveManager>();

        SaveSystem.LoadArchiveProgress(gameData);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        //Debug.LogWarning($"[GameManager] OnDisable: {name}", this);
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (TryGetSceneType(scene.name, out SceneType sceneType))
        {
            ApplySceneTracking(sceneType);
            return;
        }

        //Debug.LogWarning($"Scene '{scene.name}' tidak ada di SceneConfig GameManager!");
    }

    private void Update()
    {
        if (!isTracking) return;
        gameData.lifeTime += Time.deltaTime;
    }

    private void OnDestroy()
    {
        //Debug.LogWarning($"[GameManager] OnDestroy: {name}", this);
    }

    // ══════════════════════════════════════════
    // SESSION
    // ══════════════════════════════════════════

    public void StartSession()
    {
        gameData.ResetSession();
        isTracking = true;
    }

    public void EndSession(string cause)
    {
        isTracking = false;
        gameData.deathCause = cause;
    }

    // ══════════════════════════════════════════
    // SCORE & TRASH
    // ══════════════════════════════════════════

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

    // ══════════════════════════════════════════
    // LEVEL COMPLETION
    // ══════════════════════════════════════════

    /// <summary>
    /// Simpan hasil level ke PlayerPrefs agar dibaca MapManager saat kembali ke Map.
    /// Dipanggil sebelum Show() di ResultUI agar MapManager bisa memproses hasilnya.
    /// </summary>
    public void CompleteCurrentLevel()
    {
        string levelName = currentLevel != null
            ? currentLevel.levelName
            : SceneManager.GetActiveScene().name;

        string sceneName = currentLevel != null
            ? currentLevel.sceneName
            : SceneManager.GetActiveScene().name;

        SaveLevelResult(levelName, sceneName, gameData.totalScore, gameData.trashCollected);

        if (currentLevel == null)
            Debug.Log($"[GameManager] CompleteCurrentLevel: currentLevel null, pakai nama scene '{levelName}'");
    }

    private void SaveLevelResult(string levelName, string sceneName, int score, int trash)
    {
        PlayerPrefs.SetString("LastCompletedLevel", levelName);
        PlayerPrefs.SetString("LastCompletedScene", sceneName);
        PlayerPrefs.SetInt("LastScore", score);
        PlayerPrefs.SetInt("LastTrash", trash);
        PlayerPrefs.Save();
        Debug.Log($"[GameManager] Hasil level disimpan: level={levelName}, scene={sceneName}, score={score}, trash={trash}");
    }

    // ══════════════════════════════════════════
    // SCENE
    // ══════════════════════════════════════════

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public SceneType GetCurrentSceneType()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        return TryGetSceneType(currentScene, out SceneType sceneType)
            ? sceneType
            : SceneType.MainMenu;
    }

    public void BeginLevelSession(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("[GameManager] BeginLevelSession: level null!");
            return;
        }

        currentLevel = level;
        Debug.Log($"[GameManager] BeginLevelSession: {level.levelName}");
        StartSession();
    }

    public void SetCurrentLevel(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("[GameManager] SetCurrentLevel: level null!");
            return;
        }
        Debug.Log($"[GameManager] SetCurrentLevel: {level.levelName}");
        currentLevel = level;
    }

    // ══════════════════════════════════════════
    // ARCHIVE
    // ══════════════════════════════════════════

    public void MarkArchiveEntryAsSeen(string entryId)
    {
        if (string.IsNullOrEmpty(entryId)) return;

        if (!gameData.seenArchiveEntries.Contains(entryId))
        {
            gameData.seenArchiveEntries.Add(entryId);
            SaveSystem.SaveArchiveProgress(gameData);
        }
    }
}
