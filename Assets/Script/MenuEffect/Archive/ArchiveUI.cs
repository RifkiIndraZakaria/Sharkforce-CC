using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// ArchiveUI — Controller utama scene Archive.
///
/// SETUP HIERARCHY:
///
///   ArchiveCanvas
///   ├─ BtnBack                   (Button)
///   ├─ TabTrash                  (Button)
///   ├─ TabEnemy                  (Button)
///   ├─ BookPanel
///   │   ├─ DetailPanel           (attach ArchiveDetailPanel)
///   │   └─ GridPanel
///   │       ├─ GridContainer     (GridLayoutGroup, parent slot)
///   │       ├─ BtnPrevPage       (Button)
///   │       ├─ BtnNextPage       (Button)
///   │       └─ PageText          (TMP_Text "1/3")
///   └─ PageTurnCanvas            (Canvas sortOrder lebih tinggi)
///       └─ PageFlipImage         (attach ArchivePageTurnEffect)
///
/// CARA PAKAI:
///   1. Attach script ini ke ArchiveCanvas
///   2. Assign semua field di Inspector
///   3. Buat GridItem prefab dengan script ArchiveGridItem + Button
///   4. Pastikan GameManager ada di scene (DontDestroyOnLoad)
/// </summary>
public class ArchiveUI : MonoBehaviour
{
    // ──────────────────────────────────────────
    // Inspector
    // ──────────────────────────────────────────

    [Header("Database")]
    [SerializeField] private ArchiveDatabase database;
    [SerializeField] private GameData gameData;

    [Header("Tab Buttons")]
    [SerializeField] private Button tabTrashButton;
    [SerializeField] private Button tabEnemyButton;

    [Header("Tab Visual - warna aktif/nonaktif")]
    [SerializeField] private TMP_Text tabTrashText;
    [SerializeField] private TMP_Text tabEnemyText;
    [SerializeField] private Color tabActiveColor = new Color(1f, 0.95f, 0.5f);
    [SerializeField] private Color tabInactiveColor = new Color(0.7f, 0.7f, 0.7f);

    [Header("Grid")]
    [SerializeField] private Transform gridContainer;
    [SerializeField] private GameObject gridItemPrefab;
    [SerializeField] private int itemsPerPage = 15; // 5 kolom × 3 baris

    [Header("Navigasi Halaman")]
    [SerializeField] private Button btnPrevPage;
    [SerializeField] private Button btnNextPage;
    [SerializeField] private TMP_Text pageText;

    [Header("Detail Panel")]
    [SerializeField] private ArchiveDetailPanel detailPanel;

    [Header("Content Visibility")]
    [Tooltip("Assign BookPanel agar panel buku bisa di-hide saat page turn berjalan.")]
    [SerializeField] private CanvasGroup bookPanelCanvasGroup;

    [Header("Animasi")]
    [SerializeField] private ArchivePageTurnEffect pageTurnEffect;

    [Header("Back Button")]
    [SerializeField] private string backScene = "MainMenu";

    // ──────────────────────────────────────────
    // State
    // ──────────────────────────────────────────

    private enum ArchiveTab { Trash, Enemy }
    private ArchiveTab currentTab = ArchiveTab.Trash;

    private int currentPage = 0;
    private ArchiveEntryData selectedEntry = null;
    private ArchiveGridItem selectedGridItem = null;

    // ← TAMBAH INI
    private Dictionary<ArchiveTab, ArchiveEntryData> tabSelectedEntry
        = new Dictionary<ArchiveTab, ArchiveEntryData>();

    private List<ArchiveGridItem> activeGridItems = new List<ArchiveGridItem>();

    // ──────────────────────────────────────────
    // Unity Lifecycle
    // ──────────────────────────────────────────

    private void Start()
    {
        // Validasi
        if (database == null)
        {
            Debug.LogError("[ArchiveUI] database belum di-assign!");
            return;
        }

        if (gameData == null && GameManager.Instance != null)
            gameData = GameManager.Instance.Data;

        // Setup tombol
        tabTrashButton?.onClick.AddListener(() => SwitchTab(ArchiveTab.Trash));
        tabEnemyButton?.onClick.AddListener(() => SwitchTab(ArchiveTab.Enemy));
        btnPrevPage?.onClick.AddListener(OnPrevPage);
        btnNextPage?.onClick.AddListener(OnNextPage);

        // Tampilkan tab default
        SwitchTab(ArchiveTab.Trash, animated: false);
    }

    // ──────────────────────────────────────────
    // Tab
    // ──────────────────────────────────────────

    private void SwitchTab(ArchiveTab tab, bool animated = true)
    {
        if (tab == currentTab && animated) return;

        tabSelectedEntry[currentTab] = selectedEntry;

        currentTab = tab;
        currentPage = 0;
        selectedEntry = null;
        selectedGridItem = null;

        detailPanel?.ShowDefault();
        UpdateTabVisual();

        if (animated && pageTurnEffect != null)
            StartCoroutine(SwitchWithAnimation(
                isTurnRight: tab == ArchiveTab.Enemy));
        else
            BuildGrid();
    }

    private void UpdateTabVisual()
    {
        if (tabTrashText != null)
            tabTrashText.color = currentTab == ArchiveTab.Trash
                ? tabActiveColor : tabInactiveColor;

        if (tabEnemyText != null)
            tabEnemyText.color = currentTab == ArchiveTab.Enemy
                ? tabActiveColor : tabInactiveColor;

        if (tabTrashButton != null)
            tabTrashButton.interactable = currentTab != ArchiveTab.Trash;

        if (tabEnemyButton != null)
            tabEnemyButton.interactable = currentTab != ArchiveTab.Enemy;
    }

    // ──────────────────────────────────────────
    // Pagination
    // ──────────────────────────────────────────

    private void OnPrevPage()
    {
        if (currentPage <= 0) return;
        StartCoroutine(TurnPageCoroutine(goNext: false));
    }

    private void OnNextPage()
    {
        ArchiveEntryData[] entries = GetCurrentEntries();
        int totalPages = Mathf.CeilToInt((float)entries.Length / itemsPerPage);
        if (currentPage >= totalPages - 1) return;
        StartCoroutine(TurnPageCoroutine(goNext: true));
    }

    private IEnumerator TurnPageCoroutine(bool goNext)
    {
        // Matikan tombol selama animasi
        SetNavButtonsInteractable(false);
        SetContentVisible(false);

        if (pageTurnEffect != null)
            yield return StartCoroutine(
                pageTurnEffect.PlayPageTurn(isTurnRight: goNext));

        currentPage += goNext ? 1 : -1;
        selectedEntry = null;
        selectedGridItem = null;
        detailPanel?.ShowDefault();
        BuildGrid();

        SetContentVisible(true);
        SetNavButtonsInteractable(true);
    }

    private IEnumerator SwitchWithAnimation(bool isTurnRight)
    {
        SetNavButtonsInteractable(false);
        SetContentVisible(false);

        if (pageTurnEffect != null)
            yield return StartCoroutine(
                pageTurnEffect.PlayPageTurn(isTurnRight: isTurnRight));

        BuildGrid();
        SetContentVisible(true);
        SetNavButtonsInteractable(true);
    }

    private void SetNavButtonsInteractable(bool value)
    {
        if (value == false)
        {
            // Matikan semua tombol saat animasi sedang berjalan
            if (btnPrevPage != null) btnPrevPage.interactable = false;
            if (btnNextPage != null) btnNextPage.interactable = false;
            if (tabTrashButton != null) tabTrashButton.interactable = false;
            if (tabEnemyButton != null) tabEnemyButton.interactable = false;
        }
        else
        {
            // Saat animasi selesai, jangan paksa semua menjadi 'true'.
            // Kembalikan status tombol Tab ke aturan aslinya:
            UpdateTabVisual();

            // Kembalikan status tombol Prev/Next sesuai posisi halaman saat ini:
            ArchiveEntryData[] entries = GetCurrentEntries();
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)entries.Length / itemsPerPage));

            if (btnPrevPage != null)
                btnPrevPage.interactable = currentPage > 0;

            if (btnNextPage != null)
                btnNextPage.interactable = currentPage < totalPages - 1;
        }
    }

    private void SetContentVisible(bool visible)
    {
        if (bookPanelCanvasGroup != null)
        {
            bookPanelCanvasGroup.alpha = visible ? 1f : 0f;
            bookPanelCanvasGroup.interactable = visible;
            bookPanelCanvasGroup.blocksRaycasts = visible;
            return;
        }

        if (gridContainer != null)
            gridContainer.gameObject.SetActive(visible);

        detailPanel?.SetVisibleImmediate(visible);
    }

    // ──────────────────────────────────────────
    // Grid
    // ──────────────────────────────────────────

    private void BuildGrid()
    {
        foreach (var item in activeGridItems)
            if (item != null) Destroy(item.gameObject);
        activeGridItems.Clear();

        ArchiveEntryData[] entries = GetCurrentEntries();
        int totalPages = Mathf.Max(1,
            Mathf.CeilToInt((float)entries.Length / itemsPerPage));

        currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

        if (pageText != null)
            pageText.text = $"{currentPage + 1} / {totalPages}";

        if (btnPrevPage != null)
            btnPrevPage.interactable = currentPage > 0;
        if (btnNextPage != null)
            btnNextPage.interactable = currentPage < totalPages - 1;

        int startIndex = currentPage * itemsPerPage;
        int endIndex = Mathf.Min(startIndex + itemsPerPage, entries.Length);

        // ← Ambil entry yang tersimpan untuk tab ini
        tabSelectedEntry.TryGetValue(currentTab, out ArchiveEntryData restoredEntry);

        for (int i = startIndex; i < endIndex; i++)
        {
            ArchiveEntryData data = entries[i];
            bool unlocked = IsUnlocked(data);

            GameObject go = Instantiate(gridItemPrefab, gridContainer);
            ArchiveGridItem gridItem = go.GetComponent<ArchiveGridItem>();

            if (gridItem == null)
            {
                Debug.LogError("[ArchiveUI] gridItemPrefab tidak punya ArchiveGridItem!");
                continue;
            }

            ArchiveGridItem capturedItem = gridItem;
            gridItem.Setup(data, unlocked, (entry) =>
                OnGridItemClicked(entry, capturedItem));

            Button btn = go.GetComponent<Button>();
            if (btn != null)
                btn.onClick.AddListener(() => capturedItem.OnClick());

            // ← Restore visual selected jika entry cocok
            if (restoredEntry != null && data == restoredEntry && unlocked)
            {
                selectedEntry = restoredEntry;
                selectedGridItem = gridItem;
                gridItem.SetSelected(true);
                detailPanel?.ShowEntry(restoredEntry);
            }

            activeGridItems.Add(gridItem);
        }

        // ← Jika entry yang tersimpan tidak ada di halaman ini, tampilkan default
        if (selectedEntry == null)
            detailPanel?.ShowDefault();
    }

    private void OnGridItemClicked(ArchiveEntryData entry,
                                    ArchiveGridItem clickedItem)
    {
        // Deselect yang lama
        if (selectedGridItem != null)
            selectedGridItem.SetSelected(false);

        selectedEntry = entry;
        selectedGridItem = clickedItem;
        clickedItem.SetSelected(true);

        detailPanel?.ShowEntry(entry);
    }

    // ──────────────────────────────────────────
    // Data helpers
    // ──────────────────────────────────────────

    private ArchiveEntryData[] GetCurrentEntries()
    {
        return currentTab == ArchiveTab.Trash
            ? database.trashEntries
            : database.enemyEntries;
    }

    private bool IsUnlocked(ArchiveEntryData data)
    {
        if (data == null || gameData == null) return false;

        if (currentTab == ArchiveTab.Trash)
            return gameData.discoveredTrash.Contains(data.entryId);
        else
            return gameData.discoveredEnemies.Contains(data.entryId);
    }

    // ──────────────────────────────────────────
    // Back Button
    // ──────────────────────────────────────────

    public void OnBack()
    {
        Transition.Instance?.TransitionToScene(backScene);
    }
}
