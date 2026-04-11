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

        foreach (LevelNode node in allNodes)
        {
            if (node != null && node.Data != null)
                node.Setup(node.Data, mapData.progressData);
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
            if (connection == null || connection.drawer == null) continue;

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
        notifier?.RefreshNotification();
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
            Debug.LogError("[MapManager] LevelData null!");
            return;
        }

        if (!Progress.IsUnlocked(level)) return;

        GameManager.Instance?.BeginLevelSession(level);

        string transitionTitle = level.levelName;
        string transitionSubtitle = string.Empty;

        if (level.introDialogueScene != null)
        {
            if (!string.IsNullOrWhiteSpace(level.introDialogueScene.transitionText))
                transitionTitle = level.introDialogueScene.transitionText;

            if (!string.IsNullOrWhiteSpace(level.introDialogueScene.subTransitionText))
                transitionSubtitle = level.introDialogueScene.subTransitionText;
        }

        Transition.Instance?.TransitionToScene(level.sceneName, transitionTitle, transitionSubtitle);
    }

    // ══════════════════════════════════════════
    // PENDING RESULT (dari PlayerPrefs setelah balik ke Map)
    // ══════════════════════════════════════════

    private PendingUnlockResult ProcessPendingLevelResult()
    {
        string levelName = PlayerPrefs.GetString("LastCompletedLevel", "");
        string sceneName = PlayerPrefs.GetString("LastCompletedScene", "");

        if (string.IsNullOrEmpty(levelName) && string.IsNullOrEmpty(sceneName))
            return new PendingUnlockResult();

        int score = PlayerPrefs.GetInt("LastScore", 0);
        int trash = PlayerPrefs.GetInt("LastTrash", 0);

        // Hapus PlayerPrefs SEBELUM apply agar tidak diproses dua kali
        PlayerPrefs.DeleteKey("LastCompletedLevel");
        PlayerPrefs.DeleteKey("LastCompletedScene");
        PlayerPrefs.DeleteKey("LastScore");
        PlayerPrefs.DeleteKey("LastTrash");
        PlayerPrefs.Save();

        LevelData completedLevel = FindLevelByIdentifier(levelName, sceneName);
        if (completedLevel == null)
        {
            Debug.LogWarning($"[MapManager] Level '{levelName}' / scene '{sceneName}' tidak ditemukan di MapProgressData.");
            return new PendingUnlockResult();
        }

        return ApplyLevelCompletion(completedLevel, score, trash, true);
    }

    /// <summary>
    /// Terapkan hasil level ke MapProgressData dan simpan.
    /// scorePerCoin diambil dari GameData agar konsisten dengan sistem skor.
    /// </summary>
    private PendingUnlockResult ApplyLevelCompletion(LevelData level,
                                                     int score,
                                                     int trash,
                                                     bool saveProgress)
    {
        PendingUnlockResult result = new PendingUnlockResult();
        if (level == null) return result;

        HashSet<LevelData> unlockedBefore = new HashSet<LevelData>(
            mapData.progressData.levelProgresses
                .Where(p => p != null && p.level != null && p.isUnlocked)
                .Select(p => p.level));

        // Ambil scorePerCoin dari GameData agar satu sumber kebenaran
        float scorePerCoin = GameManager.Instance?.Data.scorePerCoin ?? 100f;

        mapData.progressData.CompleteLevel(level, score, trash, scorePerCoin);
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

    // ══════════════════════════════════════════
    // UNLOCK ANIMATION
    // ══════════════════════════════════════════

    private IEnumerator PlayUnlockSequence(PendingUnlockResult result)
    {
        HashSet<LevelData> hiddenLevels = new HashSet<LevelData>(result.newlyUnlockedLevels);
        RefreshMap(false, hiddenLevels);

        foreach (LevelData unlockedLevel in result.newlyUnlockedLevels)
            FindNode(unlockedLevel)?.PrepareForUnlockReveal();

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

    // ══════════════════════════════════════════
    // CONNECTIONS
    // ══════════════════════════════════════════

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
                connections.Add(new MapConnection { drawer = drawer, fromNode = fromNode, toNode = toNode });
                continue;
            }

            if (fallbackIndex >= orderedTargets.Count) continue;

            toNode = orderedTargets[fallbackIndex++];
            if (toNode?.Data?.requiredLevel != null)
                nodeByLevel.TryGetValue(toNode.Data.requiredLevel, out fromNode);

            if (fromNode == null || toNode == null) continue;

            connections.Add(new MapConnection { drawer = drawer, fromNode = fromNode, toNode = toNode });
        }
    }

    private void DrawConnection(MapConnection connection, bool animated)
    {
        if (connection?.drawer == null || connection.fromNode == null || connection.toNode == null) return;

        LevelData targetLevel = connection.toNode.Data;
        if (targetLevel == null) return;

        switch (targetLevel.pathMode)
        {
            case LevelPathMode.Waypoint:
                connection.drawer.DrawWaypointPathBetweenNodes(
                    connection.fromNode.RectTransform,
                    connection.toNode.RectTransform,
                    targetLevel.pathWaypoints,
                    true, animated);
                break;

            case LevelPathMode.ManualBezier:
                connection.drawer.DrawBezierBetweenNodes(
                    connection.fromNode.RectTransform,
                    connection.toNode.RectTransform,
                    targetLevel.controlPoint1,
                    targetLevel.controlPoint2,
                    true, true, animated);
                break;

            default:
                connection.drawer.DrawBezierBetweenNodes(
                    connection.fromNode.RectTransform,
                    connection.toNode.RectTransform,
                    targetLevel.controlPoint1,
                    targetLevel.controlPoint2,
                    false, true, animated);
                break;
        }
    }

    // ══════════════════════════════════════════
    // HELPERS
    // ══════════════════════════════════════════

    private bool TryGetNodesFromLineName(string lineName,
                                         Dictionary<LevelData, LevelNode> nodeByLevel,
                                         out LevelNode fromNode,
                                         out LevelNode toNode)
    {
        fromNode = null;
        toNode = null;

        if (string.IsNullOrEmpty(lineName) || !lineName.StartsWith("Line")) return false;

        string[] parts = lineName.Substring(4).Split('-');
        if (parts.Length != 2) return false;

        if (!int.TryParse(parts[0], out int fromDepth) || !int.TryParse(parts[1], out int toDepth))
            return false;

        fromNode = nodeByLevel.Values
            .Where(n => n.Data != null && GetLevelDepth(n.Data) == fromDepth)
            .OrderBy(n => GetLevelVisualOrder(n.Data))
            .FirstOrDefault();

        toNode = nodeByLevel.Values
            .Where(n => n.Data != null && GetLevelDepth(n.Data) == toDepth)
            .OrderBy(n => GetLevelVisualOrder(n.Data))
            .FirstOrDefault();

        return fromNode != null && toNode != null;
    }

    private int GetLineSortKey(BezierCurveDrawer drawer)
    {
        if (drawer == null) return int.MaxValue;
        string lineName = drawer.gameObject.name;
        if (string.IsNullOrEmpty(lineName) || !lineName.StartsWith("Line"))
            return drawer.transform.GetSiblingIndex() + 1000;
        string[] parts = lineName.Substring(4).Split('-');
        return parts.Length == 2 && int.TryParse(parts[1], out int toDepth)
            ? toDepth
            : drawer.transform.GetSiblingIndex() + 1000;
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
        return node?.RectTransform != null ? node.RectTransform.anchoredPosition.x : 0f;
    }

    private LevelNode FindNode(LevelData level)
        => allNodes.FirstOrDefault(n => n != null && n.Data == level);

    private MapConnection FindConnectionTo(LevelData level)
        => connections.FirstOrDefault(c => c?.toNode?.Data == level);

    private LevelData FindLevelByIdentifier(string levelName, string sceneName)
    {
        foreach (var progress in mapData.progressData.levelProgresses)
        {
            if (progress?.level == null)
                continue;

            if (!string.IsNullOrWhiteSpace(levelName) && progress.level.levelName == levelName)
                return progress.level;

            if (!string.IsNullOrWhiteSpace(sceneName) && progress.level.sceneName == sceneName)
                return progress.level;
        }

        return null;
    }

    // ══════════════════════════════════════════
    // NAVIGATION
    // ══════════════════════════════════════════

    public LevelNode GetAdjacentUnlockedNode(LevelNode currentNode, bool getNext)
    {
        if (currentNode == null) return null;

        List<LevelNode> unlockedNodes = allNodes
            .Where(n => n != null && n.Data != null && Progress.IsUnlocked(n.Data))
            .OrderBy(n => n.RectTransform.anchoredPosition.x)
            .ToList();

        int currentIndex = unlockedNodes.IndexOf(currentNode);
        if (currentIndex == -1) return null;

        if (getNext && currentIndex < unlockedNodes.Count - 1)
            return unlockedNodes[currentIndex + 1];
        if (!getNext && currentIndex > 0)
            return unlockedNodes[currentIndex - 1];

        return null;
    }

    // ══════════════════════════════════════════
    // RESET
    // ══════════════════════════════════════════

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
        Debug.Log("[MapManager] Save data direset!");
    }
}
