using UnityEngine;

public class MapManager : MonoBehaviour
{
    public static MapManager Instance { get; private set; }

    [SerializeField] private MapData mapData;


    public MapData Data => mapData;
    public MapProgressData Progress => mapData.progressData;

    [SerializeField] private LevelNode[] allNodes;
    [SerializeField] private FogController[] allFogs;
    [SerializeField] private MapHUD mapHUD;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Load progress dari file
        SaveSystem.LoadProgress(mapData.progressData);
        mapData.progressData.Initialize(); // ← tambahkan ini
        // Cek apakah ada level yang baru selesai
        ProcessPendingLevelResult();

        RefreshMap(false);
    }

    private void RefreshMap(bool animated)
    {
        // Update semua node
        foreach (var node in allNodes)
            node.RefreshVisual(mapData.progressData);

        // Update semua fog (Tambahkan parameter mapData.progressData di sini)
        foreach (var fog in allFogs)
            fog.RefreshFog(animated, mapData.progressData);

        // Update HUD
        mapHUD?.UpdateCoinCount();
    }

    // Dipanggil saat level selesai dari scene game
    public void OnLevelCompleted(LevelData level, int score)
    {
        int trash = GameManager.Instance?.Data.trashCollected ?? 0;
        mapData.progressData.CompleteLevel(level, score, trash);

        // Simpan progress setelah level selesai
        SaveSystem.SaveProgress(mapData.progressData);

        RefreshMap(true);
    }

    public void LoadLevel(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("LevelData null!");
            return;
        }

        //Debug.Log($"Level type: {level.GetType()}");
        //Debug.Log($"Scene: {level.sceneName}");

        if (!Progress.IsUnlocked(level)) return;

        GameManager.Instance?.SetCurrentLevel(level);
        Transition.Instance?.TransitionToScene(
            level.sceneName,
            level.levelName
        );
    }

    private void ProcessPendingLevelResult()
    {
        string levelName = PlayerPrefs.GetString("LastCompletedLevel", "");
        if (string.IsNullOrEmpty(levelName)) return;

        int score = PlayerPrefs.GetInt("LastScore", 0);
        int trash = PlayerPrefs.GetInt("LastTrash", 0);

        // Cari LevelData berdasarkan nama
        LevelData completedLevel = FindLevelByName(levelName);
        if (completedLevel != null)
        {
            mapData.progressData.CompleteLevel(completedLevel, score, trash);
            SaveSystem.SaveProgress(mapData.progressData);
            //Debug.Log($"Level selesai diproses: {levelName}");
        }

        // Hapus data sementara
        PlayerPrefs.DeleteKey("LastCompletedLevel");
        PlayerPrefs.DeleteKey("LastScore");
        PlayerPrefs.DeleteKey("LastTrash");
        PlayerPrefs.Save();
    }

    private LevelData FindLevelByName(string levelName)
    {
        foreach (var p in mapData.progressData.levelProgresses)
            if (p.level != null && p.level.levelName == levelName)
                return p.level;
        return null;
    }

    // Tambahkan di MapManager.cs
    [ContextMenu("Reset Save Data")]
    public void ResetSaveData()
    {
        SaveSystem.DeleteSave();
        SaveSystem.DeleteArchiveSave();
        SaveSystem.DeleteAllRegisteredFlags();
        mapData.progressData.ResetProgress();
        mapData.progressData.Initialize();
        GameManager.Instance?.Data.ResetArchiveProgress(saveAfterReset: false);
        RefreshMap(false);
        Debug.Log("Save data direset!");
    }
}
