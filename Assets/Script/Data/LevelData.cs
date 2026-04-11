using UnityEngine;

public enum LevelType
{
    Normal,
    Boss,
    FinalBoss
}

public enum LevelPathMode
{
    AutoBezier,
    ManualBezier,
    Waypoint
}

[CreateAssetMenu(fileName = "LevelData",
                 menuName = "Game/Map/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Info")]
    public string levelName;
    public string sceneName;
    public Sprite levelPreview;
    public LevelType levelType = LevelType.Normal;
    [TextArea(1, 3)]
    public string description;

    [Header("Dialogue Intro (Opsional)")]
    [Tooltip("Isi jika level ini masuk dulu ke scene cerita/dialog. Transition map akan mengambil teks dari DialogueScene ini.")]
    public DialogueScene introDialogueScene;

    [Header("Posisi di Peta")]
    public Vector2 mapPosition;

    [Header("Path Antar Level")]
    public LevelPathMode pathMode = LevelPathMode.AutoBezier;

    [Header("Manual Bezier")]
    public Vector2 controlPoint1;
    public Vector2 controlPoint2;

    [Header("Waypoint")]
    public Vector2[] pathWaypoints;

    [Header("Unlock")]
    public LevelData requiredLevel;

    [Header("Kabut")]
    public bool hasFogCover;

    [Header("Score")]
    public int bronzeScore = 100;
    public int silverScore = 300;
    public int goldScore = 600;
}
