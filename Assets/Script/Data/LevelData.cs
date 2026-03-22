using UnityEngine;

public enum LevelType
{
    Normal,
    Boss,
    FinalBoss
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

    [Header("Posisi di Peta")]
    public Vector2 mapPosition;

    [Header("Kurva Bezier — titik kontrol")]
    public Vector2 controlPoint1; // kontrol kurva dari level sebelumnya
    public Vector2 controlPoint2; // kontrol kurva menuju level ini

    [Header("Unlock")]
    public LevelData requiredLevel;

    [Header("Kabut")]
    public bool hasFogCover;   // apakah level ini punya kabut di depannya

    [Header("Score")]
    public int bronzeScore = 100;
    public int silverScore = 300;
    public int goldScore = 600;
}