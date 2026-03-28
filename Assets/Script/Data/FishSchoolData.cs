using UnityEngine;

/// <summary>
/// ScriptableObject konfigurasi kawanan ikan.
/// Buat asset: klik kanan di Project → Create → Game/Fish/Fish School Data
/// </summary>
[CreateAssetMenu(fileName = "FishSchoolData",
                 menuName = "Game/Fish/Fish School Data")]
public class FishSchoolData : ScriptableObject
{
    [Header("Ikan")]
    public GameObject fishPrefab;
    [Range(3, 40)] public int fishCount = 10;

    [Header("Gerakan Kawanan")]
    public float wanderSpeed = 1.2f;
    public float wanderRadius = 8f;
    public float wanderChangeInterval = 4f;

    [Header("Cohesion — Ikan mendekat ke pusat")]
    public float followSpeed = 2.5f;
    public float schoolRadius = 2f;

    [Header("Separation — Ikan menghindari sesama")]
    public float separationRadius = 0.7f;
    [Range(0f, 10f)] public float separationForce = 4f;

    [Header("Berpencar — Saat Player Mendekat")]
    public float scatterDetectRadius = 3.5f;
    public float scatterSpeed = 6f;
    public float scatterDistance = 6f;
    [Range(0f, 90f)] public float scatterAngleVariation = 55f;
    public float returnDelay = 4f;
    public float returnSpeed = 3f;

    [Header("Visual")]
    [Range(0f, 0.3f)] public float swimBobAmplitude = 0.08f;
    [Range(0f, 10f)] public float swimBobFrequency = 3f;
}
