using UnityEngine;

[CreateAssetMenu(fileName = "TrashObjectData",
                 menuName = "Game/Trash Object Data")]
public class TrashObjectData : ScriptableObject
{
    [Header("Info")]
    public string objectName;
    public int scoreValue = 10;

    [Header("Health")]
    public int maxHealth = 1;   // 1 = hancur sekali dash

    [Header("Partikel")]
    public GameObject bubbleParticlePrefab;   // gelembung saat tenggelam
    public GameObject destroyParticlePrefab;  // partikel saat hancur
    public GameObject hitParticlePrefab;      // partikel saat terkena hit

    [Header("Efek Hit")]
    public float shakeDuration = 0.15f;
    public float shakeMagnitude = 0.08f;
    public float flashDuration = 0.1f;

    [Header("Tenggelam")]
    public float sinkSpeed = 0.3f;   // kecepatan turun
    public float sinkAmplitudeX = 0.5f;   // goyang kiri kanan
    public float sinkFrequencyX = 1f;     // frekuensi goyang

    [Header("Audio")]
    public AudioClip hitSound;
    public AudioClip destroySound;
}