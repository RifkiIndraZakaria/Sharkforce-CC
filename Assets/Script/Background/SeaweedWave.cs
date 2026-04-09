using UnityEngine;

public class SeaweedWave : MonoBehaviour
{
    private Material seaweedMat;
    private float currentPush = 0f;

    [Header("Pengaturan Reaksi")]
    public float recoverySpeed = 3f; // Seberapa cepat rumput laut kembali normal

    // Nama Reference dari Shader Graph Anda (Pastikan sama persis!)
    private string shaderPropertyName = "_PushForce";

    void Start()
    {
        // Mengambil material yang terpasang pada Sprite Renderer ini
        seaweedMat = GetComponent<SpriteRenderer>().material;
    }

    void Update()
    {
        // Jika ada dorongan (tidak nol), perlahan kembalikan ke 0
        if (Mathf.Abs(currentPush) > 0.01f)
        {
            // Menggunakan Lerp untuk efek pemulihan yang mulus
            currentPush = Mathf.Lerp(currentPush, 0f, Time.deltaTime * recoverySpeed);

            // Mengirim nilai terbaru ke Shader Graph secara real-time
            seaweedMat.SetFloat(shaderPropertyName, currentPush);
        }
        else if (currentPush != 0f)
        {
            // Memastikan angkanya benar-benar 0 saat sudah sangat kecil
            currentPush = 0f;
            seaweedMat.SetFloat(shaderPropertyName, currentPush);
        }
    }

    // Fungsi ini bisa dipanggil oleh Boss, Roket, atau Ledakan
    public void HitByShockwave(float forceDirection)
    {
        // Memberikan dorongan mendadak. 
        // Angka positif mendorong ke kanan, negatif ke kiri.
        currentPush = forceDirection;
    }
}