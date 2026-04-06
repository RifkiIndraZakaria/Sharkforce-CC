using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class MapManager : MonoBehaviour
{
    private class MapConnection
    {
        public BezierCurveDrawer drawer;
        public LevelNode fromNode;
        public LevelNode toNode;
    }

    private class PendingUnlockResult
    {
        public LevelData completedLevel;
        public List<LevelData> newlyUnlockedLevels = new List<LevelData>();
        public bool HasAnimation => newlyUnlockedLevels.Count > 0;
    }

    public static MapManager Instance { get; private set; }

    [SerializeField] private MapData mapData;
    [SerializeField] private LevelNode[] allNodes;
    [SerializeField] private FogController[] allFogs;
    [SerializeField] private MapHUD mapHUD;
    [SerializeField] private float delayAfterLineReveal = 0.2f;
    [SerializeField] private float delayAfterNodeReveal = 0.18f;

    private readonly List<MapConnection> connections = new List<MapConnection>();

    public MapData Data => mapData;
    public MapProgressData Progress => mapData.progressData;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        SaveSystem.LoadProgress(mapData.progressData);
        mapData.progressData.Initialize();

        // 1. TAMBAHKAN INI: Inisialisasi semua node secara terpusat agar tidak bentrok
        foreach (LevelNode node in allNodes)
        {
            if (node != null && node.Data != null)
            {
                node.Setup(node.Data, mapData.progressData);
            }
        }

        BuildConnections();

        PendingUnlockResult pendingResult = ProcessPendingLevelResult();
        if (pendingResult.HasAnimation)
            StartCoroutine(PlayUnlockSequence(pendingResult));
        else
            RefreshMap(false);
    }

    private void RefreshMap(bool animateFog, ICollection<LevelData> hiddenLevels = null)
    {
        foreach (LevelNode node in allNodes)
        {
            if (node == null) continue;

            LevelData data = node.Data;
            bool forceHidden = data != null && hiddenLevels != null && hiddenLevels.Contains(data);
            node.RefreshVisual(mapData.progressData, forceHidden);
        }

        foreach (MapConnection connection in connections)
        {
            if (connection == null || connection.drawer == null)
                continue;

            LevelData targetLevel = connection.toNode != null ? connection.toNode.Data : null;
            bool isTemporarilyHidden = targetLevel != null && hiddenLevels != null && hiddenLevels.Contains(targetLevel);
            bool shouldShow = targetLevel != null && mapData.progressData.IsUnlocked(targetLevel) && !isTemporarilyHidden;

            if (shouldShow)
                DrawConnection(connection, false);
            else
                connection.drawer.ClearSegments();
        }

        foreach (FogController fog in allFogs)
            fog.RefreshFog(animateFog, mapData.progressData);

        mapHUD?.UpdateCoinCount();

        UpgradeButtonNotifier notifier = FindFirstObjectByType<UpgradeButtonNotifier>();
        if (notifier != null)
        {
            notifier.RefreshNotification();
        }
    }

    public void OnLevelCompleted(LevelData level, int score)
    {
        int trash = GameManager.Instance?.Data.trashCollected ?? 0;
        PendingUnlockResult result = ApplyLevelCompletion(level, score, trash, true);

        if (result.HasAnimation)
            StartCoroutine(PlayUnlockSequence(result));
        else
            RefreshMap(true);
    }

    public void LoadLevel(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("LevelData null!");
            return;
        }

        if (!Progress.IsUnlocked(level)) return;

        GameManager.Instance?.SetCurrentLevel(level);
        Transition.Instance?.TransitionToScene(level.sceneName, level.levelName);
    }

    private PendingUnlockResult ProcessPendingLevelResult()
    {
        string levelName = PlayerPrefs.GetString("LastCompletedLevel", "");
        if (string.IsNullOrEmpty(levelName))
            return new PendingUnlockResult();

        int score = PlayerPrefs.GetInt("LastScore", 0);
        int trash = PlayerPrefs.GetInt("LastTrash", 0);

        PendingUnlockResult result = new PendingUnlockResult();
        LevelData completedLevel = FindLevelByName(levelName);
        if (completedLevel != null)
            result = ApplyLevelCompletion(completedLevel, score, trash, true);

        PlayerPrefs.DeleteKey("LastCompletedLevel");
        PlayerPrefs.DeleteKey("LastScore");
        PlayerPrefs.DeleteKey("LastTrash");
        PlayerPrefs.Save();

        return result;
    }

    private PendingUnlockResult ApplyLevelCompletion(LevelData level,
                                                     int score,
                                                     int trash,
                                                     bool saveProgress)
    {
        PendingUnlockResult result = new PendingUnlockResult();
        if (level == null)
            return result;

        HashSet<LevelData> unlockedBefore = new HashSet<LevelData>(
            mapData.progressData.levelProgresses
                .Where(p => p != null && p.level != null && p.isUnlocked)
                .Select(p => p.level));

        mapData.progressData.CompleteLevel(level, score, trash);
        result.completedLevel = level;
        result.newlyUnlockedLevels = mapData.progressData.levelProgresses
            .Where(p => p != null && p.level != null && p.isUnlocked && !unlockedBefore.Contains(p.level))
            .Select(p => p.level)
            .OrderBy(GetLevelDepth)
            .ThenBy(GetLevelVisualOrder)
            .ToList();

        if (saveProgress)
            SaveSystem.SaveProgress(mapData.progressData);

        return result;
    }

    private IEnumerator PlayUnlockSequence(PendingUnlockResult result)
    {
        HashSet<LevelData> hiddenLevels = new HashSet<LevelData>(result.newlyUnlockedLevels);
        RefreshMap(false, hiddenLevels);

        foreach (LevelData unlockedLevel in result.newlyUnlockedLevels)
        {
            LevelNode node = FindNode(unlockedLevel);
            node?.PrepareForUnlockReveal();
        }

        yield return null;

        foreach (LevelData unlockedLevel in result.newlyUnlockedLevels)
        {
            MapConnection connection = FindConnectionTo(unlockedLevel);
            if (connection != null)
            {
                DrawConnection(connection, true);
                yield return new WaitForSeconds(connection.drawer.DrawDuration + delayAfterLineReveal);
            }

            LevelNode node = FindNode(unlockedLevel);
            if (node != null)
            {
                node.PlayUnlockAnimation(mapData.progressData);
                yield return new WaitForSeconds(delayAfterNodeReveal);
            }
        }

        RefreshMap(true);
    }

    private void BuildConnections()
    {
        connections.Clear();

        Dictionary<LevelData, LevelNode> nodeByLevel = allNodes
            .Where(node => node != null && node.Data != null)
            .GroupBy(node => node.Data)
            .ToDictionary(group => group.Key, group => group.First());

        List<BezierCurveDrawer> drawers = FindObjectsByType<BezierCurveDrawer>(FindObjectsSortMode.None)
            .Where(drawer => drawer != null)
            .OrderBy(GetLineSortKey)
            .ToList();

        List<LevelNode> orderedTargets = nodeByLevel.Values
            .Where(node => node.Data != null && node.Data.requiredLevel != null)
            .OrderBy(node => GetLevelDepth(node.Data))
            .ThenBy(node => GetLevelVisualOrder(node.Data))
            .ToList();

        int fallbackIndex = 0;
        foreach (BezierCurveDrawer drawer in drawers)
        {
            LevelNode fromNode = null;
            LevelNode toNode = null;

            if (TryGetNodesFromLineName(drawer.gameObject.name, nodeByLevel, out fromNode, out toNode))
            {
                connections.Add(new MapConnection
                {
                    drawer = drawer,
                    fromNode = fromNode,
                    toNode = toNode
                });
                continue;
            }

            if (fallbackIndex >= orderedTargets.Count)
                continue;

            toNode = orderedTargets[fallbackIndex++];
            if (toNode != null && toNode.Data != null && toNode.Data.requiredLevel != null)
                nodeByLevel.TryGetValue(toNode.Data.requiredLevel, out fromNode);

            if (fromNode == null || toNode == null)
                continue;

            connections.Add(new MapConnection
            {
                drawer = drawer,
                fromNode = fromNode,
                toNode = toNode
            });
        }
    }

    private void DrawConnection(MapConnection connection, bool animated)
    {
        if (connection == null || connection.drawer == null || connection.fromNode == null || connection.toNode == null)
            return;

        LevelData targetLevel = connection.toNode.Data;
        if (targetLevel == null)
            return;

        switch (targetLevel.pathMode)
        {
            case LevelPathMode.Waypoint:
                connection.drawer.DrawWaypointPathBetweenNodes(connection.fromNode.RectTransform,
                                                               connection.toNode.RectTransform,
                                                               targetLevel.pathWaypoints,
                                                               true,
                                                               animated);
                break;

            case LevelPathMode.ManualBezier:
                connection.drawer.DrawBezierBetweenNodes(connection.fromNode.RectTransform,
                                                         connection.toNode.RectTransform,
                                                         targetLevel.controlPoint1,
                                                         targetLevel.controlPoint2,
                                                         true,
                                                         true,
                                                         animated);
                break;

            default:
                connection.drawer.DrawBezierBetweenNodes(connection.fromNode.RectTransform,
                                                         connection.toNode.RectTransform,
                                                         targetLevel.controlPoint1,
                                                         targetLevel.controlPoint2,
                                                         false,
                                                         true,
                                                         animated);
                break;
        }
    }

    private bool TryGetNodesFromLineName(string lineName,
                                         Dictionary<LevelData, LevelNode> nodeByLevel,
                                         out LevelNode fromNode,
                                         out LevelNode toNode)
    {
        fromNode = null;
        toNode = null;

        if (string.IsNullOrEmpty(lineName) || !lineName.StartsWith("Line"))
            return false;

        string[] parts = lineName.Substring(4).Split('-');
        if (parts.Length != 2)
            return false;

        int fromDepth;
        int toDepth;
        if (!int.TryParse(parts[0], out fromDepth) || !int.TryParse(parts[1], out toDepth))
            return false;

        fromNode = nodeByLevel.Values
            .Where(node => node.Data != null && GetLevelDepth(node.Data) == fromDepth)
            .OrderBy(node => GetLevelVisualOrder(node.Data))
            .FirstOrDefault();

        toNode = nodeByLevel.Values
            .Where(node => node.Data != null && GetLevelDepth(node.Data) == toDepth)
            .OrderBy(node => GetLevelVisualOrder(node.Data))
            .FirstOrDefault();

        return fromNode != null && toNode != null;
    }

    private int GetLineSortKey(BezierCurveDrawer drawer)
    {
        if (drawer == null)
            return int.MaxValue;

        string lineName = drawer.gameObject.name;
        if (string.IsNullOrEmpty(lineName) || !lineName.StartsWith("Line"))
            return drawer.transform.GetSiblingIndex() + 1000;

        string[] parts = lineName.Substring(4).Split('-');
        int toDepth;
        if (parts.Length == 2 && int.TryParse(parts[1], out toDepth))
            return toDepth;

        return drawer.transform.GetSiblingIndex() + 1000;
    }

    private int GetLevelDepth(LevelData level)
    {
        int depth = 0;
        HashSet<LevelData> visited = new HashSet<LevelData>();

        while (level != null && level.requiredLevel != null && visited.Add(level))
        {
            depth++;
            level = level.requiredLevel;
        }

        return depth;
    }

    private float GetLevelVisualOrder(LevelData level)
    {
        LevelNode node = FindNode(level);
        if (node != null && node.RectTransform != null)
            return node.RectTransform.anchoredPosition.x;

        return 0f;
    }

    private LevelNode FindNode(LevelData level)
    {
        return allNodes.FirstOrDefault(node => node != null && node.Data == level);
    }

    private MapConnection FindConnectionTo(LevelData level)
    {
        return connections.FirstOrDefault(connection =>
            connection != null && connection.toNode != null && connection.toNode.Data == level);
    }

    private LevelData FindLevelByName(string levelName)
    {
        foreach (var progress in mapData.progressData.levelProgresses)
            if (progress.level != null && progress.level.levelName == levelName)
                return progress.level;
        return null;
    }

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

    // FUNGSI BARU: Mencari node sebelah kiri/kanan yang sudah di-unlock
    public LevelNode GetAdjacentUnlockedNode(LevelNode currentNode, bool getNext)
    {
        if (currentNode == null) return null;

        // Kumpulkan semua node yang sudah terbuka (unlocked)
        List<LevelNode> unlockedNodes = new List<LevelNode>();
        foreach (LevelNode node in allNodes)
        {
            if (node != null && node.Data != null && Progress.IsUnlocked(node.Data))
            {
                unlockedNodes.Add(node);
            }
        }

        // Urutkan dari Kiri ke Kanan berdasarkan posisi X di Map
        unlockedNodes.Sort((a, b) => a.RectTransform.anchoredPosition.x.CompareTo(b.RectTransform.anchoredPosition.x));

        // Cari posisi node yang sedang dipilih saat ini di dalam list
        int currentIndex = unlockedNodes.IndexOf(currentNode);
        if (currentIndex == -1) return null;

        // Kembalikan node selanjutnya atau sebelumnya
        if (getNext && currentIndex < unlockedNodes.Count - 1)
            return unlockedNodes[currentIndex + 1];

        if (!getNext && currentIndex > 0)
            return unlockedNodes[currentIndex - 1];

        return null; // Tidak ada node lagi di arah tersebut
    }
}
