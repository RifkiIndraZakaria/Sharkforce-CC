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
        if (TryGetSceneType(scene.name, out SceneType sceneType))
        {
            ApplySceneTracking(sceneType);
            return;
        }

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

        return TryGetSceneType(currentScene, out SceneType sceneType)
            ? sceneType
            : SceneType.MainMenu;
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

    // Fungsi untuk mematikan status "NEW"
    public void MarkArchiveEntryAsSeen(string entryId)
    {
        if (string.IsNullOrEmpty(entryId)) return;

        // Jika belum ada di catatan, masukkan ke catatan lalu Save
        if (!gameData.seenArchiveEntries.Contains(entryId))
        {
            gameData.seenArchiveEntries.Add(entryId);
            SaveSystem.SaveArchiveProgress(gameData);
        }
    }
}
