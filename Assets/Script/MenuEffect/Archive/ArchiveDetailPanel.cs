using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// ArchiveDetailPanel — Menampilkan detail dengan efek Typewriter & Fade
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
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text abilityText;

    [Header("Default (saat belum ada yang dipilih)")]
    [SerializeField] private Sprite defaultThumbnail;
    [SerializeField] private string defaultName = "[Pilih Data]";
    [SerializeField] private string defaultPoint = "-";
    [SerializeField] private string defaultVariant = "-";
    [SerializeField] private string defaultWhereToFind = "-";
    [SerializeField] private string defaultDescription = "Silakan pilih entri dari daftar di sebelah kanan untuk melihat detailnya.";
    [SerializeField] private string defaultHp = "-";
    [SerializeField] private string defaultAbility = "-";

    [Header("Visibility & Animation")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float typingSpeed = 0.02f; // Kecepatan ngetik per huruf

    [Header("Audio (Opsional)")]
    [SerializeField] private AudioClip onShowDetailSound;

    // Untuk melacak coroutine yang sedang berjalan agar tidak tumpang tindih
    private Coroutine typingCoroutine;
    private Coroutine fadeCoroutine;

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

        // Mainkan SFX jika ada
        if (SoundManager.Instance != null)
        {
            // Jika data memiliki suara kustom, mainkan suara tersebut
            if (data.customSelectSound != null)
            {
                SoundManager.Instance.PlaySFX(data.customSelectSound);
            }
            // Jika tidak ada suara kustom, baru mainkan suara default panel
            else if (onShowDetailSound != null)
            {
                SoundManager.Instance.PlaySFX(onShowDetailSound);
            }
        }

        UpdateContent(data);
    }

    public void ShowDefault()
    {
        // Hentikan animasi sebelumnya jika ada
        StopCurrentAnimations();

        if (thumbnailImage != null)
        {
            thumbnailImage.sprite = defaultThumbnail;
            thumbnailImage.enabled = defaultThumbnail != null;
            thumbnailImage.color = Color.white; // Reset warna
        }

        SetTexts(defaultName, defaultPoint, defaultVariant, defaultWhereToFind, defaultHp, defaultAbility);

        if (descriptionText != null)
        {
            descriptionText.text = defaultDescription;
        }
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
    // Internal & Animations
    // ──────────────────────────────────────────

    private void UpdateContent(ArchiveEntryData data)
    {
        StopCurrentAnimations();

        // 1. Set Teks Statis
        SetTexts(
            data.displayName,
            $"Poin   : {data.pointValue}",
            $"Varian: {data.variant}",
            $"Lokasi: {data.whereToFind}",
            $"HP: {data.hpValue}",             // <-- Ambil data HP
            $"Ability: {data.abilityDescription}"
        );

        // 2. Mulai Animasi Fade Thumbnail
        if (thumbnailImage != null && data.thumbnail != null)
        {
            thumbnailImage.sprite = data.thumbnail;
            thumbnailImage.enabled = true;
            fadeCoroutine = StartCoroutine(FadeInThumbnail());
        }
        else if (thumbnailImage != null)
        {
            thumbnailImage.enabled = false;
        }

        // 3. Mulai Efek Typewriter untuk Deskripsi
        if (descriptionText != null)
        {
            typingCoroutine = StartCoroutine(TypewriterEffect(data.description));
        }
    }

    private void SetTexts(string name, string point, string variant, string whereToFind, string hp, string ability)
    {
        if (nameText != null) nameText.text = name;
        if (pointText != null) pointText.text = point;
        if (variantText != null) variantText.text = variant;
        if (whereToFindText != null) whereToFindText.text = whereToFind;
        if (hpText != null) hpText.text = hp;
        if (abilityText != null) abilityText.text = ability;
    }

    private void StopCurrentAnimations()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
    }

    private IEnumerator FadeInThumbnail()
    {
        float elapsed = 0f;
        Color color = thumbnailImage.color;
        color.a = 0f; // Mulai dari transparan
        thumbnailImage.color = color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime; // unscaled agar tetap jalan meski game pause
            color.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            thumbnailImage.color = color;
            yield return null;
        }

        color.a = 1f;
        thumbnailImage.color = color;
    }

    private IEnumerator TypewriterEffect(string fullText)
    {
        descriptionText.text = ""; // Kosongkan teks di awal

        foreach (char c in fullText)
        {
            descriptionText.text += c;
            yield return new WaitForSecondsRealtime(typingSpeed);
        }
    }
}