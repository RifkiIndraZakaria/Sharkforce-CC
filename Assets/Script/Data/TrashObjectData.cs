using UnityEngine;
using System.Collections.Generic;

public enum TrashRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

public enum TrashWeightClass
{
    Light,      // Bisa dihancurkan, tidak bisa menghancurkan
    Normal,     // Biasa
    Heavy,      // Bisa menghancurkan Light & Normal
    Massive     // Bisa menghancurkan semua termasuk Heavy
}

[CreateAssetMenu(fileName = "TrashObjectData",
                 menuName = "Game/Object Data/Trash")]
public class TrashObjectData : ScriptableObject
{
    [Header("Identifikasi")]
    public string objectName;
    public int scoreValue = 10;

    [Header("Rarity")]
    public TrashRarity rarity = TrashRarity.Common;
    [Tooltip("Override weight spesifik (0 = gunakan default dari rarity)")]
    public float customSpawnWeight = 0f;

    [Header("Sprite Variations")]
    public Sprite mainSprite;
    public List<Sprite> spriteVariations = new List<Sprite>();
    public bool useWeightedSpriteVariation = false;
    public List<float> spriteVariationWeights = new List<float>();

    [Header("Visual Variations")]
    public float minScale = 0.9f;
    public float maxScale = 1.1f;
    public float minRotation = 0f;
    public float maxRotation = 360f;
    public bool canFlipX = true;
    public bool canFlipY = false;
    public List<Color> colorVariations = new List<Color>();
    [Range(0f, 1f)]
    public float colorTintStrength = 0.3f;

    [Header("Physics & Impact")]
    public TrashWeightClass weightClass = TrashWeightClass.Normal;
    [Tooltip("Massa objek (affects impact force calculation)")]
    public float mass = 1f;
    [Tooltip("Minimum velocity untuk deal damage saat tabrakan")]
    public float minImpactVelocity = 2f;
    [Tooltip("Damage multiplier saat tabrakan")]
    public float impactDamageMultiplier = 1f;
    [Tooltip("Apakah objek ini bisa menghancurkan objek lain?")]
    public bool canDestroyOthers = false;
    [Tooltip("Weight class yang bisa dihancurkan (hanya jika canDestroyOthers = true)")]
    public List<TrashWeightClass> canDestroyWeightClasses = new List<TrashWeightClass>();
    [Tooltip("Efek saat menghancurkan objek lain")]
    public GameObject impactEffectPrefab;
    [Tooltip("Sound saat menghancurkan objek lain")]
    public AudioClip impactSound;

    [Header("Health")]
    public int maxHealth = 1;

    [Header("Partikel")]
    public GameObject bubbleParticlePrefab;
    public GameObject destroyParticlePrefab;
    public GameObject hitParticlePrefab;

    [Header("Efek Hit")]
    public float shakeDuration = 0.15f;
    public float shakeMagnitude = 0.08f;
    public float flashDuration = 0.1f;

    [Header("Tenggelam")]
    public float sinkSpeed = 0.3f;
    public float sinkAmplitudeX = 0.5f;
    public float sinkFrequencyX = 1f;

    [Header("Audio")]
    public AudioClip hitSound;
    public AudioClip destroySound;

    // Helper methods
    public Sprite GetRandomSprite()
    {
        if (spriteVariations.Count == 0)
            return mainSprite;

        if (!useWeightedSpriteVariation || spriteVariationWeights.Count != spriteVariations.Count)
        {
            return spriteVariations[Random.Range(0, spriteVariations.Count)];
        }

        float totalWeight = 0f;
        foreach (var w in spriteVariationWeights) totalWeight += w;

        float random = Random.Range(0f, totalWeight);
        float current = 0f;

        for (int i = 0; i < spriteVariations.Count; i++)
        {
            current += spriteVariationWeights[i];
            if (random <= current)
                return spriteVariations[i];
        }

        return spriteVariations[spriteVariations.Count - 1];
    }

    public Color GetRandomColorTint()
    {
        if (colorVariations.Count == 0) return Color.white;
        return colorVariations[Random.Range(0, colorVariations.Count)];
    }

    public bool CanDestroy(TrashWeightClass targetWeight)
    {
        if (!canDestroyOthers) return false;
        return canDestroyWeightClasses.Contains(targetWeight);
    }
}