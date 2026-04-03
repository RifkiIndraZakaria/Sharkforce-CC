using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class BezierCurveDrawer : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] private int segments = 20;
    [SerializeField] private float lineWidth = 8f;
    [SerializeField] private float drawDuration = 0.6f;
    [SerializeField] private float fallbackCurveStrength = 0.35f;
    [SerializeField] private float fallbackCurveOffset = 0.12f;
    [SerializeField] private Sprite dotSprite;

    [Header("Warna")]
    [SerializeField] private Color unlockedColor = new Color(0.1f, 0.1f, 0.1f, 1f);
    [SerializeField] private Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

    [Header("Gizmo")]
    [SerializeField] private bool showSelectedPathGizmo = true;
    [SerializeField] private float gizmoPointRadius = 16f;
    [SerializeField] private Color gizmoLineColor = new Color(0.1f, 0.9f, 1f, 1f);
    [SerializeField] private Color gizmoControlColor = new Color(1f, 0.7f, 0.1f, 1f);
    [SerializeField] private Color gizmoWaypointColor = new Color(0.3f, 1f, 0.4f, 1f);

    private readonly List<GameObject> segmentObjects = new List<GameObject>();
    private Vector2[] cachedPoints;
    private Image hostImage;

    public float DrawDuration => drawDuration;

    private void Awake()
    {
        hostImage = GetComponent<Image>();
        if (hostImage != null)
            hostImage.enabled = false;
    }

    public void DrawBezierBetweenNodes(RectTransform fromNode,
                                       RectTransform toNode,
                                       Vector2 controlPoint1,
                                       Vector2 controlPoint2,
                                       bool useManualControlPoints,
                                       bool isUnlocked,
                                       bool animated)
    {
        if (fromNode == null || toNode == null)
        {
            ClearSegments();
            return;
        }

        RectTransform authoringSpace = ResolveAuthoringSpace(fromNode, toNode);
        Vector2 start = transform.InverseTransformPoint(fromNode.position);
        Vector2 end = transform.InverseTransformPoint(toNode.position);

        Vector2 p1 = controlPoint1;
        Vector2 p2 = controlPoint2;

        if (useManualControlPoints)
        {
            p1 = ConvertAuthoredPoint(authoringSpace, controlPoint1);
            p2 = ConvertAuthoredPoint(authoringSpace, controlPoint2);
        }
        else
        {
            CalculateFallbackControlPoints(start, end, out p1, out p2);
        }

        DrawCurve(start, p1, p2, end, isUnlocked, animated);
    }

    public void DrawWaypointPathBetweenNodes(RectTransform fromNode,
                                             RectTransform toNode,
                                             IReadOnlyList<Vector2> waypoints,
                                             bool isUnlocked,
                                             bool animated)
    {
        if (fromNode == null || toNode == null)
        {
            ClearSegments();
            return;
        }

        RectTransform authoringSpace = ResolveAuthoringSpace(fromNode, toNode);
        List<Vector2> pathPoints = new List<Vector2>();
        pathPoints.Add(transform.InverseTransformPoint(fromNode.position));

        if (waypoints != null)
        {
            for (int i = 0; i < waypoints.Count; i++)
                pathPoints.Add(ConvertAuthoredPoint(authoringSpace, waypoints[i]));
        }

        pathPoints.Add(transform.InverseTransformPoint(toNode.position));
        DrawPolyline(pathPoints, isUnlocked, animated);
    }

    public void DrawCurve(Vector2 p0, Vector2 p1,
                          Vector2 p2, Vector2 p3,
                          bool isUnlocked, bool animated)
    {
        StopAllCoroutines();
        ClearSegments();

        cachedPoints = new Vector2[Mathf.Max(2, segments + 1)];
        for (int i = 0; i < cachedPoints.Length; i++)
        {
            float t = i / (float)(cachedPoints.Length - 1);
            cachedPoints[i] = CalculateBezier(t, p0, p1, p2, p3);
        }

        if (animated && isUnlocked)
            StartCoroutine(AnimateDraw(isUnlocked));
        else
            BuildSegments(isUnlocked, cachedPoints.Length - 1);
    }

    public void DrawPolyline(IReadOnlyList<Vector2> points,
                             bool isUnlocked,
                             bool animated)
    {
        StopAllCoroutines();
        ClearSegments();

        if (points == null || points.Count < 2)
        {
            cachedPoints = null;
            return;
        }

        cachedPoints = new Vector2[points.Count];
        for (int i = 0; i < points.Count; i++)
            cachedPoints[i] = points[i];

        if (animated && isUnlocked)
            StartCoroutine(AnimateDraw(isUnlocked));
        else
            BuildSegments(isUnlocked, cachedPoints.Length - 1);
    }

    public void ClearSegments()
    {
        StopAllCoroutines();

        for (int i = 0; i < segmentObjects.Count; i++)
        {
            if (segmentObjects[i] != null)
                Destroy(segmentObjects[i]);
        }

        segmentObjects.Clear();
    }

    private void BuildSegments(bool isUnlocked, int visibleSegmentCount)
    {
        if (cachedPoints == null || cachedPoints.Length < 2)
            return;

        int targetCount = Mathf.Clamp(visibleSegmentCount, 0, cachedPoints.Length - 1);
        Color color = isUnlocked ? unlockedColor : lockedColor;

        while (segmentObjects.Count > targetCount)
        {
            int lastIndex = segmentObjects.Count - 1;
            if (segmentObjects[lastIndex] != null)
                Destroy(segmentObjects[lastIndex]);
            segmentObjects.RemoveAt(lastIndex);
        }

        for (int i = 0; i < targetCount; i++)
        {
            GameObject segment = i < segmentObjects.Count
                ? segmentObjects[i]
                : CreateSegment(i, color);

            UpdateSegment(segment.GetComponent<RectTransform>(), i, color);
        }
    }

    private GameObject CreateSegment(int index, Color color)
    {
        GameObject segment = new GameObject($"Segment_{index}");
        segment.transform.SetParent(transform, false);

        Image image = segment.AddComponent<Image>();
        image.sprite = dotSprite;
        image.color = color;

        segmentObjects.Add(segment);
        return segment;
    }

    private void UpdateSegment(RectTransform rectTransform,
                               int index,
                               Color color)
    {
        Vector2 from = cachedPoints[index];
        Vector2 to = cachedPoints[index + 1];
        Vector2 dir = to - from;

        float length = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        rectTransform.anchoredPosition = from + dir * 0.5f;
        rectTransform.sizeDelta = new Vector2(length, lineWidth);
        rectTransform.rotation = Quaternion.Euler(0f, 0f, angle);

        Image image = rectTransform.GetComponent<Image>();
        if (image != null)
            image.color = color;
    }

    private void CalculateFallbackControlPoints(Vector2 start,
                                                Vector2 end,
                                                out Vector2 control1,
                                                out Vector2 control2)
    {
        Vector2 delta = end - start;
        control1 = start + (delta * 0.35f);
        control2 = start + (delta * 0.65f);

        float arcOffset = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) * fallbackCurveOffset;
        if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
        {
            float bend = delta.y >= 0f ? arcOffset : -arcOffset;
            control1.y += bend;
            control2.y += bend;
        }
        else
        {
            float bend = delta.x >= 0f ? arcOffset : -arcOffset;
            control1.x += bend;
            control2.x += bend;
        }

        control1 = Vector2.Lerp(start, control1, 1f + fallbackCurveStrength);
        control2 = Vector2.Lerp(end, control2, 1f + fallbackCurveStrength);
    }

    private RectTransform ResolveAuthoringSpace(RectTransform fromNode,
                                                RectTransform toNode)
    {
        if (fromNode == null || toNode == null)
            return null;

        Transform current = fromNode.parent;
        while (current != null)
        {
            if (toNode.IsChildOf(current))
                return current as RectTransform;

            current = current.parent;
        }

        return fromNode.parent as RectTransform;
    }

    private Vector2 ConvertAuthoredPoint(RectTransform authoringSpace,
                                         Vector2 authoredPoint)
    {
        if (authoringSpace == null)
            return authoredPoint;

        Vector3 worldPoint = authoringSpace.TransformPoint(new Vector3(authoredPoint.x, authoredPoint.y, 0f));
        return transform.InverseTransformPoint(worldPoint);
    }

    private Vector2 CalculateBezier(float t,
                                    Vector2 p0,
                                    Vector2 p1,
                                    Vector2 p2,
                                    Vector2 p3)
    {
        float u = 1f - t;
        float uu = u * u;
        float uuu = uu * u;
        float tt = t * t;
        float ttt = tt * t;

        return uuu * p0 +
               3 * uu * t * p1 +
               3 * u * tt * p2 +
               ttt * p3;
    }

    private IEnumerator AnimateDraw(bool isUnlocked)
    {
        float elapsed = 0f;

        while (elapsed < drawDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / drawDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            int visibleCount = Mathf.Max(1,
                Mathf.CeilToInt((cachedPoints.Length - 1) * eased));

            BuildSegments(isUnlocked, visibleCount);
            yield return null;
        }

        BuildSegments(isUnlocked, cachedPoints.Length - 1);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showSelectedPathGizmo)
            return;

        if (!TryResolveLineNodes(out LevelNode fromNode, out LevelNode toNode))
            return;

        LevelData targetLevel = toNode.Data;
        if (targetLevel == null)
            return;

        RectTransform fromRect = fromNode.RectTransform;
        RectTransform toRect = toNode.RectTransform;
        RectTransform authoringSpace = ResolveAuthoringSpace(fromRect, toRect);

        Vector2 start = transform.InverseTransformPoint(fromRect.position);
        Vector2 end = transform.InverseTransformPoint(toRect.position);

        switch (targetLevel.pathMode)
        {
            case LevelPathMode.Waypoint:
                DrawWaypointGizmos(authoringSpace, start, end, targetLevel.pathWaypoints);
                break;

            case LevelPathMode.ManualBezier:
                DrawBezierGizmos(authoringSpace,
                                 start,
                                 end,
                                 targetLevel.controlPoint1,
                                 targetLevel.controlPoint2,
                                 true);
                break;

            default:
                DrawBezierGizmos(authoringSpace,
                                 start,
                                 end,
                                 targetLevel.controlPoint1,
                                 targetLevel.controlPoint2,
                                 false);
                break;
        }
    }

    private void DrawBezierGizmos(RectTransform authoringSpace,
                                  Vector2 start,
                                  Vector2 end,
                                  Vector2 authoredControl1,
                                  Vector2 authoredControl2,
                                  bool useManual)
    {
        Vector2 control1;
        Vector2 control2;

        if (useManual)
        {
            control1 = ConvertAuthoredPoint(authoringSpace, authoredControl1);
            control2 = ConvertAuthoredPoint(authoringSpace, authoredControl2);
        }
        else
        {
            CalculateFallbackControlPoints(start, end, out control1, out control2);
        }

        Vector2 previous = start;
        Gizmos.color = gizmoLineColor;
        for (int i = 1; i <= Mathf.Max(2, segments); i++)
        {
            float t = i / (float)Mathf.Max(2, segments);
            Vector2 point = CalculateBezier(t, start, control1, control2, end);
            Gizmos.DrawLine(ToWorld(previous), ToWorld(point));
            previous = point;
        }

        Gizmos.color = gizmoControlColor;
        Gizmos.DrawLine(ToWorld(start), ToWorld(control1));
        Gizmos.DrawLine(ToWorld(end), ToWorld(control2));
        Gizmos.DrawSphere(ToWorld(control1), gizmoPointRadius);
        Gizmos.DrawSphere(ToWorld(control2), gizmoPointRadius);
        Gizmos.DrawSphere(ToWorld(start), gizmoPointRadius * 0.9f);
        Gizmos.DrawSphere(ToWorld(end), gizmoPointRadius * 0.9f);
    }

    private void DrawWaypointGizmos(RectTransform authoringSpace,
                                    Vector2 start,
                                    Vector2 end,
                                    IReadOnlyList<Vector2> authoredWaypoints)
    {
        List<Vector2> previewPoints = new List<Vector2> { start };

        if (authoredWaypoints != null)
        {
            for (int i = 0; i < authoredWaypoints.Count; i++)
                previewPoints.Add(ConvertAuthoredPoint(authoringSpace, authoredWaypoints[i]));
        }

        previewPoints.Add(end);

        Gizmos.color = gizmoLineColor;
        for (int i = 0; i < previewPoints.Count - 1; i++)
            Gizmos.DrawLine(ToWorld(previewPoints[i]), ToWorld(previewPoints[i + 1]));

        Gizmos.color = gizmoWaypointColor;
        for (int i = 1; i < previewPoints.Count - 1; i++)
            Gizmos.DrawSphere(ToWorld(previewPoints[i]), gizmoPointRadius);

        Gizmos.DrawSphere(ToWorld(start), gizmoPointRadius * 0.9f);
        Gizmos.DrawSphere(ToWorld(end), gizmoPointRadius * 0.9f);
    }

    private bool TryResolveLineNodes(out LevelNode fromNode, out LevelNode toNode)
    {
        fromNode = null;
        toNode = null;

        if (!TryParseLineDepths(gameObject.name, out int fromDepth, out int toDepth))
            return false;

        LevelNode[] nodes = FindObjectsByType<LevelNode>(FindObjectsSortMode.None);
        if (nodes == null || nodes.Length == 0)
            return false;

        fromNode = nodes
            .Where(node => node != null && node.Data != null && GetLevelDepth(node.Data) == fromDepth)
            .OrderBy(node => node.RectTransform != null ? node.RectTransform.anchoredPosition.x : 0f)
            .FirstOrDefault();

        toNode = nodes
            .Where(node => node != null && node.Data != null && GetLevelDepth(node.Data) == toDepth)
            .OrderBy(node => node.RectTransform != null ? node.RectTransform.anchoredPosition.x : 0f)
            .FirstOrDefault();

        return fromNode != null && toNode != null;
    }

    private bool TryParseLineDepths(string lineName, out int fromDepth, out int toDepth)
    {
        fromDepth = 0;
        toDepth = 0;

        if (string.IsNullOrEmpty(lineName) || !lineName.StartsWith("Line"))
            return false;

        string[] parts = lineName.Substring(4).Split('-');
        if (parts.Length != 2)
            return false;

        return int.TryParse(parts[0], out fromDepth) && int.TryParse(parts[1], out toDepth);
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

    private Vector3 ToWorld(Vector2 localPoint)
    {
        return transform.TransformPoint(new Vector3(localPoint.x, localPoint.y, 0f));
    }
}
