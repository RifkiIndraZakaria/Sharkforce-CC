using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

public class BossCameraZoom : MonoBehaviour
{
    public static BossCameraZoom Instance { get; private set; }

    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private float defaultOrthoSize = 5f;
    [SerializeField] private float zoomSpeed = 3f;

    [Header("Stage View Settings")]
    [SerializeField] private Transform stageCenter;     // Titik tengah stage
    [SerializeField] private float stageZoomSize = 8f;  // Atur angka ini agar stage muat di layar

    private float targetSize;
    private float currentSize;
    private Transform originalFollow;

    private void Awake()
    {
        Instance = this;
        targetSize = defaultOrthoSize;
        currentSize = defaultOrthoSize;
    }

    private void Update()
    {
        currentSize = Mathf.Lerp(currentSize, targetSize, Time.unscaledDeltaTime * zoomSpeed);
        cinemachineCamera.Lens.OrthographicSize = currentSize;
    }

    // Zoom ke target lalu pindah ke tengah stage
    public IEnumerator ZoomToTargetThenStage(Transform target, float zoomSize, float holdDuration)
    {
        // Simpan target kamera awal (biasanya Player)
        originalFollow = cinemachineCamera.Follow;

        // 1. Arahkan kamera ke boss & Zoom In
        if (target != null)
            cinemachineCamera.Follow = target;

        targetSize = zoomSize;
        yield return new WaitForSecondsRealtime(0.8f);

        // Tahan sebentar di wajah boss
        yield return new WaitForSecondsRealtime(holdDuration);

        // 2. Pindah ke tengah stage & Zoom Out
        if (stageCenter != null)
        {
            cinemachineCamera.Follow = stageCenter;
        }
        else
        {
            Debug.LogWarning("Stage Center belum di-assign di Inspector BossCameraZoom!");
        }

        // Set ukuran kamera agar stage terlihat luas
        targetSize = stageZoomSize;
        yield return new WaitForSecondsRealtime(0.8f);
    }

    // Dipanggil dari BossCinematic saat battle akan dimulai
    public void ReturnToPlayer()
    {
        if (originalFollow != null)
        {
            cinemachineCamera.Follow = originalFollow;
        }
        targetSize = defaultOrthoSize;
    }

    public void SetZoom(float size)
    {
        targetSize = size;
    }

    public void ResetZoom()
    {
        targetSize = defaultOrthoSize;
    }
}