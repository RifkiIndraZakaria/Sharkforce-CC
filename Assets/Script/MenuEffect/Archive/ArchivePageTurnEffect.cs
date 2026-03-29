using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// ArchivePageTurnEffect — Animasi lembaran kertas saat pindah halaman.
/// Menggunakan satu Image yang di-scale dan fade untuk simulasi
/// kertas yang "terlempar" dari buku.
///
/// SETUP:
///   - Pasang di GameObject child Canvas (di atas semua UI lain)
///   - Assign pageFlipImage → Image berbentuk persegi panjang
///     dengan sprite kertas / warna krem
///   - Pastikan Sort Order Canvas ini lebih tinggi dari canvas buku
///
/// CARA PAKAI:
///   yield return StartCoroutine(
///       pageEffect.PlayPageTurn(flipFromLeft: true));
/// </summary>
public class ArchivePageTurnEffect : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Image yang dianimasikan sebagai lembaran kertas.")]
    [SerializeField] private RectTransform pageRect;
    [SerializeField] private CanvasGroup pageCanvasGroup;

    [Header("Animasi")]
    [SerializeField] private float duration = 0.35f;

    [Tooltip("Lebar layar animasi dalam unit UI (biasanya 500–800).")]
    [SerializeField] private float sweepWidth = 600f;

    private void Awake()
    {
        // Sembunyikan di awal
        if (pageCanvasGroup != null) pageCanvasGroup.alpha = 0f;
    }

    /// <summary>
    /// Putar animasi halaman.
    /// flipFromLeft = true  → kertas menyapu dari kiri ke kanan (halaman berikutnya)
    /// flipFromLeft = false → kertas menyapu dari kanan ke kiri (halaman sebelumnya)
    /// </summary>
    public IEnumerator PlayPageTurn(bool flipFromLeft = true)
    {
        if (pageRect == null || pageCanvasGroup == null) yield break;

        float startX = flipFromLeft ? -sweepWidth : sweepWidth;
        float endX = flipFromLeft ? sweepWidth : -sweepWidth;
        float midX = 0f;

        // ── FASE 1: Kertas masuk dari sisi awal ke tengah ──────────
        float elapsed = 0f;
        float halfDur = duration * 0.5f;
        pageCanvasGroup.alpha = 1f;

        while (elapsed < halfDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDur);
            float e = 1f - Mathf.Pow(1f - t, 2f); // ease out quad

            pageRect.anchoredPosition = new Vector2(
                Mathf.Lerp(startX, midX, e),
                pageRect.anchoredPosition.y);

            // Sedikit skala horizontal menyempit → efek kertas melengkung
            float scaleX = Mathf.Lerp(1f, 0.05f, e);
            pageRect.localScale = new Vector3(scaleX, 1f, 1f);

            yield return null;
        }

        // ── FASE 2: Kertas keluar dari tengah ke sisi akhir ─────────
        elapsed = 0f;
        while (elapsed < halfDur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDur);
            float e = t * t; // ease in quad

            pageRect.anchoredPosition = new Vector2(
                Mathf.Lerp(midX, endX, e),
                pageRect.anchoredPosition.y);

            float scaleX = Mathf.Lerp(0.05f, 1f, t);
            pageRect.localScale = new Vector3(scaleX, 1f, 1f);

            // Fade out di paruh akhir
            pageCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

            yield return null;
        }

        // Reset
        pageCanvasGroup.alpha = 0f;
        pageRect.anchoredPosition = new Vector2(0f, pageRect.anchoredPosition.y);
        pageRect.localScale = Vector3.one;
    }
}