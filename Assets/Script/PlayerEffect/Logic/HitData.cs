using UnityEngine;

public enum HitSourceType
{
    Unknown,
    PlayerDash
}

public struct HitData
{
    public GameObject Attacker { get; }
    public GameObject SourceObject { get; }
    public int Damage { get; }
    public Vector2 HitPoint { get; }
    public Vector2 Direction { get; }
    public HitSourceType SourceType { get; }

    public HitData(GameObject attacker, GameObject sourceObject, int damage, Vector2 hitPoint, Vector2 direction, HitSourceType sourceType = HitSourceType.Unknown)
    {
        Attacker = attacker;
        SourceObject = sourceObject;
        Damage = damage;
        HitPoint = hitPoint;
        Direction = direction;
        SourceType = sourceType;
    }
}
