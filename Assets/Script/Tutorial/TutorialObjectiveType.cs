public enum TutorialObjectiveType
{
    None,           // hanya tampilkan teks, tidak ada objective
    Move,           // gerak ke arah tertentu
    Dash,           // lakukan dash
    DestroyObject,  // hancurkan object tertentu
    CollectItem,    // kumpulkan item
    EnterWater,     // masuk ke dalam air
    Custom          // objective custom — dicek dari script lain
}