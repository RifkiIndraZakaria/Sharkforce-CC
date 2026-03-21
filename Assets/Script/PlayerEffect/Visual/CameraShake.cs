using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    [SerializeField] private CinemachineCamera cinemachineCamera;

    private CinemachineBasicMultiChannelPerlin noise;
    private Coroutine shakeCoroutine;

    private void Awake()
    {
        Instance = this;
        noise = cinemachineCamera
                   .GetComponent<CinemachineBasicMultiChannelPerlin>();
    }

    public void Shake(float duration, float magnitude)
    {
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeSequence(duration, magnitude));
    }

    private IEnumerator ShakeSequence(float duration, float magnitude)
    {
        noise.AmplitudeGain = magnitude;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            // Lerp ke nol saat mendekati akhir
            noise.AmplitudeGain = Mathf.Lerp(magnitude, 0f,
                                  elapsed / duration);
            yield return null;
        }

        noise.AmplitudeGain = 0f;
    }
}