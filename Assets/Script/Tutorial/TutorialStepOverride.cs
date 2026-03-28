using UnityEngine;

/// <summary>
/// Menghubungkan TutorialStep (ScriptableObject) dengan objek-objek
/// di Hierarchy yang perlu diaktifkan atau dinonaktifkan pada step tersebut.
///
/// Ini adalah jembatan antara DATA tutorial (TutorialStep asset)
/// dan SCENE (GameObject di Hierarchy seperti BossShip, obstacles, NPC).
///
/// ─── CARA PAKAI ───────────────────────────────────────────────────────────
///
///  1. Pasang script ini pada GameObject di scene (misal "TutorialOverrides").
///
///  2. Di Inspector, tambahkan entry baru di array "Step Overrides".
///
///  3. Tiap entry berisi:
///       • step               → drag TutorialStep asset dari Project
///       • objectsToActivate  → drag GameObject yang ingin DINYALAKAN
///                              saat step ini dimulai (misal: BossShip)
///       • objectsToDeactivate→ drag GameObject yang ingin DIMATIKAN
///                              saat step ini dimulai (misal: barrier, obstacle)
///
///  4. TutorialManager akan memanggil ApplyOverride() secara otomatis
///     pada saat yang tepat.
///
/// ─── CONTOH ALUR CERITA ────────────────────────────────────────────────────
///
///  Step "Awas Boss":
///    objectsToActivate   = [ BossShip ]       ← boss muncul
///    objectsToDeactivate = [ BarrierKiri,
///                            BarrierKanan ]   ← penghalang dibuka
///
///  Step "Selamat":
///    objectsToActivate   = [ PanelVictory ]   ← panel kemenangan muncul
///    objectsToDeactivate = [ BossShip ]       ← boss disembunyikan
///
/// </summary>
public class TutorialStepOverride : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    // Data
    // ─────────────────────────────────────────────────────────────────────────

    [System.Serializable]
    public class StepOverride
    {
        [Tooltip("Drag TutorialStep asset dari folder Project ke sini.\n" +
                 "Step ini yang akan memicu perubahan objek di bawah.")]
        public TutorialStep step;

        [Space(4)]

        [Tooltip("Objek-objek yang akan di-SetActive(TRUE) ketika step ini dimulai.\n" +
                 "Contoh: BossShip, NPC, efek partikel, area baru.")]
        public GameObject[] objectsToActivate;

        [Tooltip("Objek-objek yang akan di-SetActive(FALSE) ketika step ini dimulai.\n" +
                 "Contoh: barrier, obstacle, UI lama, objek yang sudah tidak relevan.")]
        public GameObject[] objectsToDeactivate;
    }

    [Tooltip("Daftar semua override per step.\n" +
             "Tambah entry baru untuk setiap step yang membutuhkan perubahan objek.")]
    [SerializeField] private StepOverride[] stepOverrides;

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Cari override yang sesuai dengan step ini.
    /// Dipanggil oleh TutorialManager sebelum mengeksekusi aksi step.
    /// </summary>
    /// <param name="step">Step yang sedang berjalan.</param>
    /// <returns>Override yang cocok, atau null jika tidak ada.</returns>
    public StepOverride GetOverride(TutorialStep step)
    {
        if (step == null) return null;

        foreach (var o in stepOverrides)
        {
            if (o != null && o.step == step)
                return o;
        }

        return null;
    }

    /// <summary>
    /// Langsung terapkan override untuk step tertentu:
    ///   • Aktifkan semua objectsToActivate
    ///   • Nonaktifkan semua objectsToDeactivate
    ///
    /// Dipanggil oleh TutorialManager.ApplyStepOverride().
    /// </summary>
    /// <param name="step">Step yang override-nya ingin diterapkan.</param>
    public void ApplyOverride(TutorialStep step)
    {
        StepOverride over = GetOverride(step);
        if (over == null) return;

        // ── Aktifkan ──────────────────────────────────────────────────────────
        if (over.objectsToActivate != null)
        {
            foreach (var obj in over.objectsToActivate)
            {
                if (obj != null)
                    obj.SetActive(true);
            }
        }

        // ── Nonaktifkan ───────────────────────────────────────────────────────
        if (over.objectsToDeactivate != null)
        {
            foreach (var obj in over.objectsToDeactivate)
            {
                if (obj != null)
                    obj.SetActive(false);
            }
        }
    }
}
