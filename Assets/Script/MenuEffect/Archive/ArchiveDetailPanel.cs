using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ArchiveDetailPanel — Panel kiri buku yang menampilkan
/// detail entry yang sedang dipilih dari grid.
///
/// SETUP HIERARCHY:
///   DetailPanel
///   ├─ ThumbnailImage   (Image — gambar besar object)
///   ├─ NameText         (TMP_Text)
///   ├─ PointText        (TMP_Text)
///   ├─ VariantText      (TMP_Text)
///   ├─ WhereToFindText  (TMP_Text)
///   └─ DescriptionText  (TMP_Text)
/// </summary>
public class ArchiveDetailPanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image thumbnailImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text pointText;
    [SerializeField] private TMP_Text variantText;
    [SerializeField] private TMP_Text whereToFindText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Default (saat belum ada yang dipilih)")]
    [SerializeField] private Sprite defaultThumbnail;
    [SerializeField] private string defaultName = "[Trash Name]";
    [SerializeField] private string defaultPoint = "[Point]";
    [SerializeField] private string defaultVariant = "[Variant]";
    [SerializeField] private string defaultWhereToFind = "[Where To Find]";
    [SerializeField] private string defaultDescription = "Pilih object dari daftar di sebelah kanan.";

    [Header("Visibility")]
    [SerializeField] private CanvasGroup canvasGroup;

    // ──────────────────────────────────────────
    // Unity Lifecycle
    // ──────────────────────────────────────────

    private void Awake()
    {
        ShowDefault();
    }

    // ──────────────────────────────────────────
    // Public API
    // ──────────────────────────────────────────

    public void ShowEntry(ArchiveEntryData data)
    {
        if (data == null)
        {
            ShowDefault();
            return;
        }

        UpdateContent(data);
    }

    public void ShowDefault()
    {
        if (thumbnailImage != null)
        {
            thumbnailImage.sprite = defaultThumbnail;
            thumbnailImage.enabled = defaultThumbnail != null;
        }

        SetTexts(defaultName, defaultPoint, defaultVariant,
                 defaultWhereToFind, defaultDescription);
    }

    public void SetVisibleImmediate(bool visible)
    {
        if (canvasGroup == null)
        {
            gameObject.SetActive(visible);
            return;
        }

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }

    // ──────────────────────────────────────────
    // Internal
    // ──────────────────────────────────────────

    private void UpdateContent(ArchiveEntryData data)
    {
        if (thumbnailImage != null)
        {
            thumbnailImage.sprite = data.thumbnail;
            thumbnailImage.enabled = data.thumbnail != null;
        }

        SetTexts(
            data.displayName,
            $"Poin: {data.pointValue}",
            $"Varian: {data.variant}",
            $"Lokasi: {data.whereToFind}",
            data.description
        );
    }

    private void SetTexts(string name, string point,
                           string variant, string whereToFind,
                           string description)
    {
        if (nameText != null) nameText.text = name;
        if (pointText != null) pointText.text = point;
        if (variantText != null) variantText.text = variant;
        if (whereToFindText != null) whereToFindText.text = whereToFind;
        if (descriptionText != null) descriptionText.text = description;
    }
}
