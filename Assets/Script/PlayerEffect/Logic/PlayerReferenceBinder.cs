using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Pusat referensi untuk prefab Player.
/// Gunakan komponen ini agar script lain tidak perlu menyimpan
/// terlalu banyak drag-reference internal prefab.
/// </summary>
public class PlayerReferenceBinder : MonoBehaviour
{
    [Header("Core")]
    [SerializeField] private Rigidbody2D playerRigidbody;
    [SerializeField] private PlayerAnimator playerAnimator;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerDash playerDash;
    [SerializeField] private PlayerFollowMouse playerFollowMouse;
    [SerializeField] private PlayerWaterPhysics playerWaterPhysics;
    [SerializeField] private PlayerWaterTrail playerWaterTrail;

    [Header("Visual")]
    [SerializeField] private Light2D playerLight;
    [SerializeField] private Transform normalRoot;
    [SerializeField] private ParticleSystem waterTrailParticle;

    [Header("Scene References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private PressureGaugeUI pressureGaugeUI;
    [SerializeField] private WaterSurfaceEffect waterSurfaceEffect;
    [SerializeField] private MapManager mapManager;
    [SerializeField] private GameOverUI gameOverUI;
    [SerializeField] private Image lowHealthVignetteImage;

    public Rigidbody2D PlayerRigidbody => playerRigidbody;
    public PlayerAnimator PlayerAnimator => playerAnimator;
    public PlayerHealth PlayerHealth => playerHealth;
    public PlayerDash PlayerDash => playerDash;
    public PlayerFollowMouse PlayerFollowMouse => playerFollowMouse;
    public PlayerWaterPhysics PlayerWaterPhysics => playerWaterPhysics;
    public PlayerWaterTrail PlayerWaterTrail => playerWaterTrail;
    public Light2D PlayerLight => playerLight;
    public Transform NormalRoot => normalRoot;
    public ParticleSystem WaterTrailParticle => waterTrailParticle;
    public Camera MainCamera => mainCamera != null ? mainCamera : Camera.main;
    public PressureGaugeUI PressureGaugeUI => pressureGaugeUI;
    public WaterSurfaceEffect WaterSurfaceEffect => waterSurfaceEffect;
    public MapManager MapManager => mapManager;
    public GameOverUI GameOverUI => gameOverUI;
    public Image LowHealthVignetteImage => lowHealthVignetteImage;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnValidate()
    {
        ResolveReferences();
    }

    [ContextMenu("Resolve Player References")]
    public void ResolveReferences()
    {
        playerRigidbody ??= GetComponent<Rigidbody2D>();
        playerAnimator ??= GetComponent<PlayerAnimator>();
        playerHealth ??= GetComponent<PlayerHealth>();
        playerDash ??= GetComponent<PlayerDash>();
        playerFollowMouse ??= GetComponent<PlayerFollowMouse>();
        playerWaterPhysics ??= GetComponent<PlayerWaterPhysics>();
        playerWaterTrail ??= GetComponent<PlayerWaterTrail>();

        playerLight ??= GetComponentInChildren<Light2D>(true);
        waterTrailParticle ??= GetComponentInChildren<ParticleSystem>(true);
        normalRoot ??= transform;

        RefreshSceneReferences();
    }

    public void RegisterLowHealthVignette(Image image)
    {
        if (image == null)
            return;

        lowHealthVignetteImage = image;
    }

    public void RefreshSceneReferences()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
            mainCamera = FindFirstObjectByType<Camera>();

        pressureGaugeUI = FindFirstObjectByType<PressureGaugeUI>();
        waterSurfaceEffect = FindFirstObjectByType<WaterSurfaceEffect>();
        mapManager = FindFirstObjectByType<MapManager>();
        gameOverUI = FindFirstObjectByType<GameOverUI>();

        if (lowHealthVignetteImage == null)
            lowHealthVignetteImage = FindImageByNameContains("vignette")
                ?? FindImageByNameContains("lowhealth");
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneReferences();
    }

    private Image FindImageByNameContains(string keyword)
    {
        Image[] images = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var image in images)
        {
            if (image == null)
                continue;

            if (image.name.ToLowerInvariant().Contains(keyword))
                return image;
        }

        return null;
    }
}
