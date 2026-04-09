using UnityEngine;
//using static UnityEditor.Searcher.SearcherWindow.Alignment;

public class WaterSurfaceEffect : MonoBehaviour
{
    [Header("Ukuran permukaan")]
    [SerializeField] private float surfaceWidth = 20f;
    [SerializeField] private int nodeCount = 60;
    [SerializeField] private float meshDepth = 10f; // seberapa dalam area air berwarna

    [Header("Gelombang pasif")]
    [SerializeField] private float passiveWaveHeight = 0.05f;
    [SerializeField] private float passiveWaveSpeed = 0.8f;

    [Header("Reaksi splash")]
    [SerializeField] private float splashForce = 0.4f;
    [SerializeField] private float splashDamping = 0.98f;
    [SerializeField] private float splashSpread = 0.03f;
    [SerializeField] private float splashRadius = 1.5f;

    [Header("Warna air")]
    [SerializeField] private Color waterColor = new Color(0.2f, 0.6f, 1f, 0.7f);

    private LineRenderer lineRenderer;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Mesh waterMesh;

    private float[] yPositions;
    private float[] velocities;
    private float[] xPositions;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        // Set sorting layer dan order secara eksplisit
        meshRenderer.sortingLayerName = "Water"; // ganti sesuai layer kamu
        meshRenderer.sortingOrder = 0;            // sesuaikan angkanya

        waterMesh = new Mesh();
        waterMesh.name = "WaterMesh";
        meshFilter.mesh = waterMesh;

        // Set warna material
        meshRenderer.material.color = waterColor;

        InitializeSurface();
    }

    private void InitializeSurface()
    {
        yPositions = new float[nodeCount];
        velocities = new float[nodeCount];
        xPositions = new float[nodeCount];

        lineRenderer.positionCount = nodeCount;

        float startX = transform.position.x - surfaceWidth / 2f;
        float spacing = surfaceWidth / (nodeCount - 1);

        for (int i = 0; i < nodeCount; i++)
        {
            xPositions[i] = startX + i * spacing;
            yPositions[i] = 0f;
            velocities[i] = 0f;
        }
    }

    private void Update()
    {
        UpdateWave();
        UpdateMesh();
    }

    private void UpdateWave()
    {
        // 1. Hitung pantulan pegas (spring) untuk setiap node secara mandiri
        for (int i = 0; i < nodeCount; i++)
        {
            float springForce = -0.04f * yPositions[i];
            velocities[i] += springForce;
            velocities[i] *= splashDamping;
            yPositions[i] += velocities[i];
        }

        // 2. Siapkan array sementara untuk menyimpan nilai sebaran kiri dan kanan
        float[] leftDeltas = new float[nodeCount];
        float[] rightDeltas = new float[nodeCount];

        // Hitung seberapa besar dorongan ke kiri dan ke kanan
        for (int i = 0; i < nodeCount; i++)
        {
            if (i > 0)
            {
                leftDeltas[i] = splashSpread * (yPositions[i] - yPositions[i - 1]);
                velocities[i - 1] += leftDeltas[i];
            }
            if (i < nodeCount - 1)
            {
                rightDeltas[i] = splashSpread * (yPositions[i] - yPositions[i + 1]);
                velocities[i + 1] += rightDeltas[i];
            }
        }

        // 3. Terapkan sebaran tersebut ke posisi Y dan update LineRenderer
        for (int i = 0; i < nodeCount; i++)
        {
            if (i > 0)
                yPositions[i - 1] += leftDeltas[i];
            if (i < nodeCount - 1)
                yPositions[i + 1] += rightDeltas[i];

            // Kalkulasi gelombang pasif
            float passive = Mathf.Sin(Time.time * passiveWaveSpeed + xPositions[i]) * passiveWaveHeight;

            // Update garis air di layar
            lineRenderer.SetPosition(i, new Vector3(
                xPositions[i],
                transform.position.y + yPositions[i] + passive,
                transform.position.z
            ));
        }
    }

    private void UpdateMesh()
    {
        int vertCount = nodeCount * 2;
        int triCount = (nodeCount - 1) * 6;

        Vector3[] vertices = new Vector3[vertCount];
        int[] triangles = new int[triCount];
        Color[] colors = new Color[vertCount];

        for (int i = 0; i < nodeCount; i++)
        {
            float passive = Mathf.Sin(Time.time * passiveWaveSpeed + xPositions[i])
                            * passiveWaveHeight;

            // Titik atas — ikut gelombang
            vertices[i] = new Vector3(
                xPositions[i] - transform.position.x,
                yPositions[i] + passive,
                0f
            );

            // Titik bawah — tetap di kedalaman
            vertices[i + nodeCount] = new Vector3(
                xPositions[i] - transform.position.x,
                -meshDepth,
                0f
            );

            // Warna atas lebih terang, bawah lebih gelap
            colors[i] = waterColor;
            colors[i + nodeCount] = new Color(
                waterColor.r * 0.4f,
                waterColor.g * 0.4f,
                waterColor.b * 0.6f,
                waterColor.a
            );
        }

        // Susun segitiga
        int t = 0;
        for (int i = 0; i < nodeCount - 1; i++)
        {
            // Segitiga 1
            triangles[t] = i;
            triangles[t + 1] = i + nodeCount;
            triangles[t + 2] = i + 1;

            // Segitiga 2
            triangles[t + 3] = i + 1;
            triangles[t + 4] = i + nodeCount;
            triangles[t + 5] = i + nodeCount + 1;

            t += 6;
        }

        waterMesh.Clear();
        waterMesh.vertices = vertices;
        waterMesh.triangles = triangles;
        waterMesh.colors = colors;
        waterMesh.RecalculateNormals();
    }

    public void Splash(float xPosition, float force)
    {
        for (int i = 0; i < nodeCount; i++)
        {
            float distance = Mathf.Abs(xPositions[i] - xPosition);
            if (distance < splashRadius)
            {
                float impact = (1f - distance / splashRadius) * force * splashForce;
                velocities[i] -= impact;
            }
        }
    }
}
