using UnityEngine;

[CreateAssetMenu(fileName = "MapData",
                 menuName = "Game/Map/Map Data")]
public class MapData : ScriptableObject
{
    public string mapName;
    public Sprite mapBackground; // ilustrasi peta
    public LevelData[] levels;        // semua level di peta ini
    public MapProgressData progressData;  // data progress player
}