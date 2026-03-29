/// <summary>
/// Tipe-tipe objective tutorial.
///
/// CARA KERJA TIAP TIPE:
///
///   None          → Objective dekoratif, tidak pernah selesai sendiri.
///                   Gunakan untuk teks informasi di panel objective.
///
///   Move          → Selesai saat player bergerak sejauh moveDistance
///                   ke arah moveDirection dari posisi awal step.
///
///   ReachPosition → Selesai saat player mendekati Transform target
///                   dalam radius tertentu. Lebih presisi dari Move.
///
///   Dash          → Selesai saat player melakukan dash.
///
///   DestroyObject → Selesai saat ObjectiveTarget dengan objectiveId
///                   yang cocok dihancurkan. Bisa spesifik per-object,
///                   tidak hanya berdasarkan tag.
///
///   DestroyByTag  → Selesai saat DestructibleObject dengan targetTag
///                   yang cocok dihancurkan (sistem lama, tetap kompatibel).
///
///   CollectItem   → Selesai saat item dengan targetTag dikumpulkan.
///
///   EnterZone     → Selesai saat player masuk ke TriggerZone dengan
///                   objectiveId yang cocok.
///
///   EnterWater    → Selesai saat player menyentuh air.
///
///   SurviveTime   → Selesai setelah player bertahan selama surviveSeconds
///                   tanpa mati (dicek setiap frame di TutorialManager).
///
///   Custom        → Selesai via ReportCustomObjective(objectiveId).
///                   Gunakan untuk event yang tidak masuk kategori lain.
/// </summary>
public enum TutorialObjectiveType
{
    None,
    Move,
    ReachPosition,
    Dash,
    DestroyObject,
    DestroyByTag,
    CollectItem,
    EnterZone,
    EnterWater,
    SurviveTime,
    Custom
}