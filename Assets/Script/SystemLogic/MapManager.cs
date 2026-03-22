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
        RefreshMap(false);
    }

    private void RefreshMap(bool animated)
    {
        // Update semua node
        foreach (var node in allNodes)
            node.RefreshVisual(mapData.progressData);

        // Update semua fog
        foreach (var fog in allFogs)
            fog.RefreshFog(animated);

        // Update HUD
        mapHUD?.UpdateTrashCount();
    }

    // Dipanggil saat level selesai dari scene game
    public void OnLevelCompleted(LevelData level, int score)
    {
        int trash = GameManager.Instance?.Data.trashCollected ?? 0;
        mapData.progressData.CompleteLevel(level, score, trash);
        RefreshMap(true);
    }

    public void LoadLevel(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("LevelData null!");
            return;
        }

        Debug.Log($"Level type: {level.GetType()}");
        Debug.Log($"Scene: {level.sceneName}");

        if (!Progress.IsUnlocked(level)) return;

        GameManager.Instance?.SetCurrentLevel(level);
        Transition.Instance?.TransitionToScene(
            level.sceneName,
            level.levelName
        );
    }
}