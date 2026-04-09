using UnityEngine;

/// <summary>
/// ObjectiveTarget — Komponen yang dipasang di GameObject
/// yang ingin dijadikan target objective spesifik.
///
/// ═══════════════════════════════════════════
/// CARA PAKAI:
///
///   1. Pasang script ini di GameObject target
///      (misal: SampahKaleng_01, ZonaCheckpoint, dll).
///
///   2. Isi objectiveId dengan string unik.
///      Contoh: "sampah_kaleng_1"
///
///   3. Di TutorialStep Inspector, buat ObjectiveData dengan:
///        objectiveType = DestroyObject (atau EnterZone)
///        objectiveId   = "sampah_kaleng_1"  ← harus sama persis!
///
///   4. Script ini melaporkan ke ObjectiveManager secara otomatis.
///      Tidak perlu modifikasi di DestructibleObject atau script lain.
///
/// TIPE YANG DIDUKUNG:
///   • DestroyObject → laporan dikirim saat OnDestroy() dipanggil
///   • EnterZone     → laporan dikirim saat player masuk Collider trigger
///
/// ═══════════════════════════════════════════
/// </summary>
public class ObjectiveTarget : MonoBehaviour
{
    [Tooltip("ID unik yang harus cocok dengan objectiveId di ObjectiveData.\n" +
             "Contoh: 'sampah_kaleng_1', 'zona_checkpoint_A'")]
    [SerializeField] public string objectiveId;

    [Tooltip("Pilih bagaimana objective ini dilaporkan:\n" +
             "  OnDestroyed  → lapor saat GameObject ini dihancurkan\n" +
             "  OnPlayerEnter → lapor saat player masuk trigger collider")]
    [SerializeField] private ReportMode reportMode = ReportMode.OnDestroyed;

    // ── Report mode ───────────────────────────────────────────────
    public enum ReportMode
    {
        OnDestroyed,    // cocok untuk DestroyObject
        OnPlayerEnter,  // cocok untuk EnterZone
    }

    // ── OnDestroyed ───────────────────────────────────────────────
    private void OnDestroy()
    {
        // Cegah eksekusi jika object hancur karena scene sedang ditutup/ganti level
        if (!gameObject.scene.isLoaded) return;

        if (reportMode != ReportMode.OnDestroyed) return;
        if (string.IsNullOrEmpty(objectiveId)) return;

        ObjectiveManager.Instance?.ReportDestroyById(objectiveId);
    }

    // ── OnPlayerEnter ─────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (reportMode != ReportMode.OnPlayerEnter) return;
        if (string.IsNullOrEmpty(objectiveId)) return;
        if (!other.CompareTag("Player")) return;

        ObjectiveManager.Instance?.ReportEnterZone(objectiveId);
    }
}
