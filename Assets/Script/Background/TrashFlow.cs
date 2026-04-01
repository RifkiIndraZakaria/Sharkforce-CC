using System.Collections.Generic;
using UnityEngine;

public class TrashFlow : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private GameObject segmentPrefab;
    [SerializeField] private Sprite[] flowSprites;
    [SerializeField] private int segmentCount = 16;

    [Header("Shape")]
    [SerializeField] private float spacing = 0.6f;
    [SerializeField] private float amplitude = 0.35f;
    [SerializeField] private float frequency = 1.5f;

    [Header("Motion")]
    [SerializeField] private float flowSpeed = 1.5f;
    [SerializeField] private float waveSpeed = 2f;
    [SerializeField] private bool horizontalFlow = true;

    [Header("Visual Variation")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.8f, 1.2f);
    [SerializeField] private float rotationOffset = 12f;

    private class SegmentData
    {
        public Transform transform;
        public SpriteRenderer spriteRenderer;
        public float baseOffset;
        public float randomPhase;
        public float scale;
    }

    private readonly List<SegmentData> segments = new();

    private void Start()
    {
        for (int i = 0; i < segmentCount; i++)
        {
            GameObject obj = Instantiate(segmentPrefab, transform);
            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();

            if (sr != null && flowSprites.Length > 0)
                sr.sprite = flowSprites[Random.Range(0, flowSprites.Length)];

            float randomScale = Random.Range(scaleRange.x, scaleRange.y);
            obj.transform.localScale = Vector3.one * randomScale;

            segments.Add(new SegmentData
            {
                transform = obj.transform,
                spriteRenderer = sr,
                baseOffset = i * spacing,
                randomPhase = Random.Range(0f, 10f),
                scale = randomScale
            });
        }
    }

    private void Update()
    {
        float t = Time.time;

        float totalLength = segmentCount * spacing;

        for (int i = 0; i < segments.Count; i++)
        {
            SegmentData seg = segments[i];

            float flowPos = (seg.baseOffset + t * flowSpeed) % totalLength;
            float wave = Mathf.Sin((flowPos * frequency) + (t * waveSpeed) + seg.randomPhase) * amplitude;

            Vector3 localPos;
            if (horizontalFlow)
                localPos = new Vector3(flowPos - totalLength * 0.5f, wave, 0f);
            else
                localPos = new Vector3(wave, flowPos - totalLength * 0.5f, 0f);

            seg.transform.localPosition = localPos;

            float angle = Mathf.Cos((flowPos * frequency) + (t * waveSpeed) + seg.randomPhase) * rotationOffset;
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
