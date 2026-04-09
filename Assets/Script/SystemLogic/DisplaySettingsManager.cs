using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System.Collections;

public class DisplaySettingsManager : MonoBehaviour
{
    public static DisplaySettingsManager Instance { get; private set; }

    private const string ResolutionIndexKey = "Display.ResolutionIndex";
    private const string FullscreenKey = "Display.Fullscreen";
    private const string AspectRatioKey = "Display.AspectRatio";

    private static readonly (int width, int height)[] FixedResolutions = new[]
    {
        (1280, 720),
        (1600, 900),
        (1920, 1080),
    };

    private Resolution[] resolutions;
    private readonly List<string> resolutionOptions = new List<string>();

    private static readonly (float width, float height, string label)[] SupportedAspectRatios = new[]
    {
        (16f, 9f,  "16:9"),
        (16f, 10f, "16:10"),
        (4f,  3f,  "4:3"),
        (21f, 9f,  "21:9"),
        (19f, 6f,  "19:6"),
    };

    public IReadOnlyList<string> ResolutionOptions => resolutionOptions;
    public int CurrentResolutionIndex { get; private set; }
    public bool IsFullscreen { get; private set; }
    public string CurrentAspectRatio { get; private set; } = "16:9";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeResolutions();
        LoadSettings();
        ApplyCurrentSettings();
    }

    private void InitializeResolutions()
    {
        // FIX: Ambil refresh rate dari monitor aktif agar tidak ditolak oleh sistem (Mencegah Black Screen)
        RefreshRate currentRefreshRate = Screen.currentResolution.refreshRateRatio;

        resolutions = FixedResolutions
            .Select(resolution => new Resolution
            {
                width = resolution.width,
                height = resolution.height,
                refreshRateRatio = currentRefreshRate
            })
            .ToArray();

        resolutionOptions.Clear();
        foreach (var r in resolutions)
            resolutionOptions.Add($"{r.width} x {r.height}");
    }

    private int FindCurrentResolutionIndex()
    {
        for (int i = 0; i < resolutions.Length; i++)
        {
            if (resolutions[i].width == Screen.width &&
                resolutions[i].height == Screen.height)
                return i;
        }
        return FindClosestResolutionIndex(Screen.width, Screen.height);
    }

    // FIX: Cari resolusi terdekat berdasarkan width & height target yang spesifik
    private int FindClosestResolutionIndex(int targetWidth, int targetHeight)
    {
        int closestIndex = 0;
        float smallestDiff = float.MaxValue;

        for (int i = 0; i < resolutions.Length; i++)
        {
            float diff = Mathf.Abs(resolutions[i].width - targetWidth) +
                         Mathf.Abs(resolutions[i].height - targetHeight);

            if (diff < smallestDiff)
            {
                smallestDiff = diff;
                closestIndex = i;
            }
        }

        return Mathf.Clamp(closestIndex, 0, resolutions.Length - 1);
    }

    private void LoadSettings()
    {
        // Cari index resolusi saat ini dari screen aktif dulu sebagai default
        int defaultIndex = FindCurrentResolutionIndex();

        CurrentResolutionIndex = Mathf.Clamp(
            PlayerPrefs.GetInt(ResolutionIndexKey, defaultIndex),
            0,
            resolutions.Length - 1
        );

        IsFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

        string savedAspectRatio = PlayerPrefs.GetString(AspectRatioKey, "16:9");
        string detectedAspectRatio = DetectAspectRatio(
            resolutions[CurrentResolutionIndex].width,
            resolutions[CurrentResolutionIndex].height
        );

        string[] availableAspectRatios = GetAvailableAspectRatios();
        CurrentAspectRatio = availableAspectRatios.Contains(savedAspectRatio)
            ? savedAspectRatio
            : detectedAspectRatio;
    }

    public void SetResolution(int index)
    {
        if (resolutions == null || resolutions.Length == 0) return;

        CurrentResolutionIndex = Mathf.Clamp(index, 0, resolutions.Length - 1);

        // FIX: Update CurrentAspectRatio agar sesuai dengan resolusi yang dipilih
        var res = resolutions[CurrentResolutionIndex];
        CurrentAspectRatio = DetectAspectRatio(res.width, res.height);

        ApplyCurrentSettings();
        SaveSettings();

        Debug.Log($"SetResolution: {res.width}x{res.height}, detected aspect: {CurrentAspectRatio}");
    }

    // FIX: SetAspectRatio yang benar — cari resolusi terbaik untuk aspect ratio tersebut
    public void SetAspectRatio(string aspectRatioLabel)
    {
        var aspectRatio = SupportedAspectRatios.FirstOrDefault(ar => ar.label == aspectRatioLabel);
        if (aspectRatio.label == null)
        {
            Debug.LogWarning($"Aspect ratio '{aspectRatioLabel}' tidak ditemukan.");
            return;
        }

        CurrentAspectRatio = aspectRatioLabel;

        // Cari resolusi yang paling cocok untuk aspect ratio ini
        int bestIndex = FindBestResolutionForAspectRatio(aspectRatio.width, aspectRatio.height);
        CurrentResolutionIndex = bestIndex;

        ApplyCurrentSettings();
        SaveSettings();

        Debug.Log($"SetAspectRatio: {aspectRatioLabel} → {resolutions[bestIndex].width}x{resolutions[bestIndex].height}");
    }

    // FIX: Cari resolusi yang paling cocok berdasarkan aspect ratio, bukan width+height
    private int FindBestResolutionForAspectRatio(float widthRatio, float heightRatio)
    {
        float targetAspect = widthRatio / heightRatio;
        int bestIndex = 0;
        float smallestAspectDiff = float.MaxValue;
        int highestHeight = 0;

        for (int i = 0; i < resolutions.Length; i++)
        {
            float resAspect = (float)resolutions[i].width / resolutions[i].height;
            float aspectDiff = Mathf.Abs(resAspect - targetAspect);

            // Prioritaskan aspect ratio yang tepat, lalu pilih resolusi tertinggi yang tersedia
            if (aspectDiff < smallestAspectDiff - 0.01f)
            {
                smallestAspectDiff = aspectDiff;
                bestIndex = i;
                highestHeight = resolutions[i].height;
            }
            else if (aspectDiff < smallestAspectDiff + 0.01f && resolutions[i].height > highestHeight)
            {
                // Aspect ratio sama persis, ambil resolusi lebih tinggi
                bestIndex = i;
                highestHeight = resolutions[i].height;
            }
        }

        return Mathf.Clamp(bestIndex, 0, resolutions.Length - 1);
    }

    // FIX: Deteksi aspect ratio dari dimensi resolusi
    private string DetectAspectRatio(int width, int height)
    {
        float aspect = (float)width / height;
        string closest = "16:9";
        float smallestDiff = float.MaxValue;

        foreach (var ar in SupportedAspectRatios)
        {
            float arValue = ar.width / ar.height;
            float diff = Mathf.Abs(aspect - arValue);
            if (diff < smallestDiff)
            {
                smallestDiff = diff;
                closest = ar.label;
            }
        }

        return closest;
    }

    public void SetFullscreen(bool isFullscreen)
    {
        IsFullscreen = isFullscreen;
        ApplyCurrentSettings();
        SaveSettings();
    }

    // FIX: Refresh sekarang juga menerapkan settings setelah load
    public void Refresh()
    {
        // Simpan resolusi aktif saat ini sebelum rebuild list
        int savedWidth = resolutions != null && resolutions.Length > 0
            ? resolutions[CurrentResolutionIndex].width
            : Screen.width;
        int savedHeight = resolutions != null && resolutions.Length > 0
            ? resolutions[CurrentResolutionIndex].height
            : Screen.height;

        InitializeResolutions();

        // Setelah list di-rebuild, cari ulang index berdasarkan resolusi yang sebelumnya aktif
        CurrentResolutionIndex = FindClosestResolutionIndex(savedWidth, savedHeight);
        CurrentAspectRatio = DetectAspectRatio(
            resolutions[CurrentResolutionIndex].width,
            resolutions[CurrentResolutionIndex].height
        );

        Debug.Log($"[Refresh] Restored to {resolutions[CurrentResolutionIndex].width}x" +
                  $"{resolutions[CurrentResolutionIndex].height}");
    }

    private void ApplyCurrentSettings()
    {
        if (resolutions == null || resolutions.Length == 0) return;

        Resolution selected = resolutions[CurrentResolutionIndex];
        ApplyResolutionDirectly(selected);
    }

    private void ApplyResolutionDirectly(Resolution resolution)
    {
        try
        {
            // Gunakan ExclusiveFullScreen untuk mencegah layar hitam (Black Screen)
            FullScreenMode mode = IsFullscreen
                ? FullScreenMode.ExclusiveFullScreen
                : FullScreenMode.Windowed;

            Screen.SetResolution(resolution.width, resolution.height, mode, resolution.refreshRateRatio);
            Debug.Log($"Resolution applied: {resolution.width}x{resolution.height}, Mode: {mode}");

            // FIX: Jalankan reset hitbox UI karena ukuran layar baru saja berubah saat Time.timeScale = 0
            StartCoroutine(RefreshUIHitboxes());
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to set resolution: {e.Message}. Trying fallback...");
            FullScreenMode mode = IsFullscreen ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed;
            Screen.SetResolution(resolution.width, resolution.height, mode);
            StartCoroutine(RefreshUIHitboxes());
        }
    }

    // FUNGSI BARU: Memaksa Unity mereset input dan UI Hitbox
    private IEnumerator RefreshUIHitboxes()
    {
        // 1. Tunggu 0.1 detik (mengabaikan pause game) agar OS selesai me-resize layar
        yield return new WaitForSecondsRealtime(0.1f);

        // 2. Paksa Canvas menghitung ulang posisi dan hitbox semua tombol UI
        Canvas.ForceUpdateCanvases();

        // 3. SIMPAN referensi EventSystem ke variabel lokal terlebih dahulu!
        var currentEventSystem = UnityEngine.EventSystems.EventSystem.current;

        if (currentEventSystem != null)
        {
            // Simpan tombol yang sedang di-highlight
            GameObject lastSelected = currentEventSystem.currentSelectedGameObject;

            // MATIKAN KOMPONENNYA SAJA, JANGAN GameObject-nya
            currentEventSystem.enabled = false;

            yield return null; // Tunggu 1 frame

            currentEventSystem.enabled = true;

            // Kembalikan fokus ke tombol terakhir jika ada
            if (lastSelected != null)
            {
                currentEventSystem.SetSelectedGameObject(lastSelected);
            }
        }
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetInt(ResolutionIndexKey, CurrentResolutionIndex);
        PlayerPrefs.SetInt(FullscreenKey, IsFullscreen ? 1 : 0);
        PlayerPrefs.SetString(AspectRatioKey, CurrentAspectRatio);
        PlayerPrefs.Save();
    }

    public string[] GetAvailableAspectRatios()
    {
        return resolutions
            .Select(r => DetectAspectRatio(r.width, r.height))
            .Distinct()
            .ToArray();
    }

    public Resolution GetResolutionAtIndex(int index)
    {
        if (index >= 0 && index < resolutions.Length)
            return resolutions[index];
        return Screen.currentResolution;
    }
}
