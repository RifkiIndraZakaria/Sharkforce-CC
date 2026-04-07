using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// ArchiveGridItem — Satu slot di grid archive.
/// Menampilkan thumbnail object jika sudah di-discover,
/// atau ikon gembok jika masih terkunci.
///
/// SETUP PREFAB (GridItem):
///   - Image "Background"     → background slot
///   - Image "Thumbnail"      → gambar object (aktif saat unlock)
///   - Image "LockIcon"       → sprite gembok  (aktif saat lock)
///   - Button component untuk klik
/// </summary>
public class ArchiveGridItem : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private Image thumbnailImage;
    [SerializeField] private GameObject lockOverlay;   // GameObject berisi ikon gembok
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Button selfButton;
    [SerializeField] private GameObject newBadgeObject;

    [Header("Warna")]
    [SerializeField] private Color unlockedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
    [SerializeField] private Color lockedColor = new Color(0.3f, 0.3f, 0.35f, 1f);
    [SerializeField] private Color selectedColor = new Color(1f, 0.9f, 0.5f, 1f);
    [SerializeField] private Color hoverColor = new Color(0.85f, 0.85f, 1f, 1f);

    // ──────────────────────────────────────────
    // State
    // ──────────────────────────────────────────

    private ArchiveEntryData entryData;
    private bool isUnlocked = false;
    private bool isSelected = false;
    private System.Action<ArchiveEntryData> onClickCallback;
    private System.Action<ArchiveEntryData> onSelectedCallback;
    private ArchiveEntryData currentData;


    // ──────────────────────────────────────────
    // Setup
    // ──────────────────────────────────────────

    public void Setup(ArchiveEntryData data, bool unlocked,
                      System.Action<ArchiveEntryData> onClick)
    {
        entryData = data;
        isUnlocked = unlocked;
        onClickCallback = onClick;

        Refresh();

        if (newBadgeObject != null)
        {
            // Tampilkan "NEW" jika item terbuka (unlocked) DAN belum ada di daftar "seen"
            bool isNew = isUnlocked && !GameManager.Instance.Data.seenArchiveEntries.Contains(data.entryId);
            newBadgeObject.SetActive(isNew);
        }
    }

    private void Refresh()
    {
        if (isUnlocked)
        {
            // Tampilkan thumbnail
            if (thumbnailImage != null && entryData?.thumbnail != null)
            {
                thumbnailImage.sprite = entryData.thumbnail;
                thumbnailImage.enabled = true;
            }
            if (lockOverlay != null) lockOverlay.SetActive(false);
            if (backgroundImage != null)
                backgroundImage.color = isSelected ? selectedColor : unlockedColor;
        }
        else
        {
            // Sembunyikan thumbnail, tampilkan gembok
            if (thumbnailImage != null) thumbnailImage.enabled = false;
            if (lockOverlay != null) lockOverlay.SetActive(true);
            if (backgroundImage != null)
                backgroundImage.color = lockedColor;
        }
    }

    // ──────────────────────────────────────────
    // Public API
    // ──────────────────────────────────────────

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (backgroundImage != null && isUnlocked)
            backgroundImage.color = selected ? selectedColor : unlockedColor;
    }

    public ArchiveEntryData EntryData => entryData;
    public bool IsUnlocked => isUnlocked;

    // ──────────────────────────────────────────
    // Interaction
    // ──────────────────────────────────────────

    public void OnClick()
    {
        if (!isUnlocked) return;

        // TAMBAHAN: Matikan tulisan NEW dan simpan catatannya
        if (newBadgeObject != null && newBadgeObject.activeSelf)
        {
            newBadgeObject.SetActive(false);
            GameManager.Instance.MarkArchiveEntryAsSeen(entryData.entryId);
        }

        onClickCallback?.Invoke(entryData);
    }

    public void OnPointerEnter(PointerEventData _)
    {
        if (!isUnlocked || isSelected) return;
        if (backgroundImage != null)
            backgroundImage.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData _)
    {
        if (!isUnlocked || isSelected) return;
        if (backgroundImage != null)
            backgroundImage.color = unlockedColor;
    }
}