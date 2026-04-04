using UnityEngine;
using System.Collections; // Wajib ditambahkan untuk menggunakan Coroutine

public class UpgradeButtonNotifier : MonoBehaviour
{
    [System.Serializable]
    private class UpgradeCostTrack
    {
        public MapProgressData.UpgradeType type;
        public int[] levelCosts;
        public int maxLevel = 5;
    }

    [Header("Data")]
    [SerializeField] private MapData mapData;

    [Header("Notification")]
    [SerializeField] private GameObject redDotNotification;

    [Header("Animation Settings")]
    [SerializeField] private float blinkSpeed = 5f; // Kecepatan kedipan
    [SerializeField] private float minScale = 0.8f; // Ukuran terkecil saat berdenyut
    [SerializeField] private float maxScale = 1.2f; // Ukuran terbesar saat berdenyut

    [Header("Upgrade Costs")]
    [SerializeField] private UpgradeCostTrack[] upgradeCosts;

    // Tambahan variabel untuk menyimpan status animasi
    private Coroutine blinkCoroutine;
    private Vector3 originalScale;

    private void Awake()
    {
        // Simpan ukuran asli red dot saat game pertama kali dimulai
        if (redDotNotification != null)
        {
            originalScale = redDotNotification.transform.localScale;
        }
    }

    private void OnEnable()
    {
        RefreshNotification();
    }

    private void Start()
    {
        RefreshNotification();
    }

    private void OnDisable()
    {
        // Pastikan Coroutine berhenti saat objek dimatikan untuk mencegah error
        StopBlinking();
    }

    public void RefreshNotification()
    {
        if (redDotNotification == null)
            return;

        bool shouldShow = false;

        if (mapData != null && mapData.progressData != null)
        {
            SaveSystem.LoadProgress(mapData.progressData);
            MapProgressData progress = mapData.progressData;
            int coin = progress.totalCoin;

            if (upgradeCosts != null)
            {
                foreach (UpgradeCostTrack track in upgradeCosts)
                {
                    if (track == null) continue;

                    int currentLevel = progress.GetUpgradeLevel(track.type);
                    int maxLevel = GetMaxLevel(track);
                    if (currentLevel >= maxLevel) continue;

                    int cost = GetCost(track, currentLevel);
                    if (coin >= cost)
                    {
                        shouldShow = true;
                        break;
                    }
                }
            }
        }

        redDotNotification.SetActive(shouldShow);

        // --- LOGIKA ANIMASI DITAMBAHKAN DI SINI ---
        if (shouldShow)
        {
            // Mulai animasi jika red dot muncul dan animasi belum berjalan
            if (blinkCoroutine == null)
            {
                blinkCoroutine = StartCoroutine(BlinkAnimation());
            }
        }
        else
        {
            // Hentikan animasi jika red dot disembunyikan
            StopBlinking();
        }
    }

    // Coroutine untuk membuat efek denyut (pulsing)
    private IEnumerator BlinkAnimation()
    {
        while (true)
        {
            // Menggunakan fungsi Sinus untuk menghasilkan nilai transisi yang halus (bolak-balik)
            float t = (Mathf.Sin(Time.time * blinkSpeed) + 1f) / 2f;
            float currentScale = Mathf.Lerp(minScale, maxScale, t);

            // Terapkan skala baru ke red dot
            redDotNotification.transform.localScale = originalScale * currentScale;

            yield return null; // Tunggu ke frame berikutnya
        }
    }

    // Fungsi bantuan untuk menghentikan animasi dan mereset ukuran
    private void StopBlinking()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        // Kembalikan ukuran ke ukuran semula saat animasi berhenti
        if (redDotNotification != null)
        {
            redDotNotification.transform.localScale = originalScale;
        }
    }

    private int GetMaxLevel(UpgradeCostTrack track)
    {
        if (track == null) return 0;
        if (track.levelCosts != null && track.levelCosts.Length > 0)
            return track.levelCosts.Length;

        return Mathf.Max(0, track.maxLevel);
    }

    private int GetCost(UpgradeCostTrack track, int currentLevel)
    {
        if (track == null || track.levelCosts == null || track.levelCosts.Length == 0)
            return int.MaxValue;

        int index = Mathf.Clamp(currentLevel, 0, track.levelCosts.Length - 1);
        return Mathf.Max(0, track.levelCosts[index]);
    }
}