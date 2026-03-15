using UnityEngine;

public class WaterSurfaceEffect : MonoBehaviour
{
    [Header("Ukuran permukaan")]
    [SerializeField] private float surfaceWidth = 20f;   // lebar total permukaan air
    [SerializeField] private int nodeCount = 60;          // jumlah titik — makin banyak makin halus

    [Header("Gelombang pasif")]
    [SerializeField] private float passiveWaveHeight = 0.05f;  // tinggi gelombang normal
    [SerializeField] private float passiveWaveSpeed = 0.8f;   // kecepatan gelombang normal

    [Header("Reaksi splash")]
    [SerializeField] private float splashForce = 3f;   // seberapa kuat dorongan saat player masuk
    [SerializeField] private float splashDamping = 0.98f; // seberapa cepat gelombang mereda (0-1)
    [SerializeField] private float splashSpread = 0.05f; // seberapa cepat gelombang menyebar ke samping
    [SerializeField] private float splashRadius = 2f;   // radius titik yang terpengaruh saat splash

    private LineRenderer lineRenderer;
    private float[] yPositions;   // posisi Y setiap titik
    private float[] velocities;   // kecepatan Y setiap titik
    private float[] xPositions;   // posisi X setiap titik

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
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
    }

    private void UpdateWave()
    {
        for (int i = 0; i < nodeCount; i++)
        {
            float passive = Mathf.Sin(Time.time * passiveWaveSpeed + xPositions[i])
                            * passiveWaveHeight;

            float springForce = -0.04f * yPositions[i];
            velocities[i] += springForce;
            velocities[i] *= splashDamping;
            yPositions[i] += velocities[i];

            if (i > 0)
            {
                velocities[i - 1] += splashSpread * (yPositions[i] - yPositions[i - 1]);
                yPositions[i - 1] += splashSpread * (yPositions[i] - yPositions[i - 1]);
            }
            if (i < nodeCount - 1)
            {
                velocities[i + 1] += splashSpread * (yPositions[i] - yPositions[i + 1]);
                yPositions[i + 1] += splashSpread * (yPositions[i] - yPositions[i + 1]);
            }

            // SetPosition langsung di sini — tidak perlu UpdateLineRenderer() terpisah
            lineRenderer.SetPosition(i, new Vector3(
                xPositions[i],
                transform.position.y + yPositions[i] + passive,
                transform.position.z
            ));
        }
    }

    // Dipanggil saat player masuk air
    public void Splash(float xPosition, float force)
    {
        for (int i = 0; i < nodeCount; i++)
        {
            float distance = Mathf.Abs(xPositions[i] - xPosition);

            if (distance < splashRadius)
            {
                // splashForce sebagai pengali dari force yang masuk
                float impact = (1f - distance / splashRadius) * force * splashForce;
                velocities[i] -= impact;
            }
        }
    }
}
