using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class BezierCurveDrawer : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] private int segments = 20;
    [SerializeField] private float lineWidth = 8f;
    [SerializeField] private Sprite dotSprite;        // sprite titik kecil untuk garis putus

    [Header("Warna")]
    [SerializeField] private Color unlockedColor = new Color(0.1f, 0.1f, 0.1f, 1f);
    [SerializeField] private Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

    private List<GameObject> segments_go = new List<GameObject>();

    public void DrawCurve(Vector2 p0, Vector2 p1,
                          Vector2 p2, Vector2 p3,
                          bool isUnlocked, bool animated)
    {
        // Bersihkan segment lama
        foreach (var s in segments_go)
            Destroy(s);
        segments_go.Clear();

        // Hitung semua titik di kurva
        Vector2[] points = new Vector2[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            points[i] = CalculateBezier(t, p0, p1, p2, p3);
        }

        if (animated && isUnlocked)
            StartCoroutine(AnimateDraw(points, isUnlocked));
        else
            BuildSegments(points, isUnlocked, points.Length);
    }

    private void BuildSegments(Vector2[] points, bool isUnlocked, int count)
    {
        Color color = isUnlocked ? unlockedColor : lockedColor;

        for (int i = 0; i < count - 1; i++)
        {
            Vector2 from = points[i];
            Vector2 to = points[i + 1];

            // Buat GameObject per segment
            GameObject seg = new GameObject($"Segment_{i}");
            seg.transform.SetParent(transform, false);

            Image img = seg.AddComponent<Image>();
            img.sprite = dotSprite;
            img.color = color;

            RectTransform rt = seg.GetComponent<RectTransform>();

            // Hitung posisi, rotasi, dan panjang segment
            Vector2 dir = to - from;
            float length = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            rt.anchoredPosition = from + dir * 0.5f;
            rt.sizeDelta = new Vector2(length, lineWidth);
            rt.rotation = Quaternion.Euler(0f, 0f, angle);

            segments_go.Add(seg);
        }
    }

    private Vector2 CalculateBezier(float t,
        Vector2 p0, Vector2 p1,
        Vector2 p2, Vector2 p3)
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

    private IEnumerator AnimateDraw(Vector2[] points, bool isUnlocked)
    {
        float duration = 0.6f;
        float elapsed = 0f;
        int lastCount = 0;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            int count = Mathf.Max(2,
                          Mathf.FloorToInt(t * points.Length));

            // Tambah segment baru saja tanpa rebuild semua
            if (count > lastCount)
            {
                BuildSegments(points, isUnlocked, count);
                lastCount = count;
            }

            yield return null;
        }

        BuildSegments(points, isUnlocked, points.Length);
    }
}