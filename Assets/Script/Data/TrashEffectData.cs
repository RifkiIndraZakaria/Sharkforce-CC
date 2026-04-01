using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "TrashEffectData", menuName = "Game/Trash Effect Data")]
public class TrashEffectData : ScriptableObject
{
    [Header("Effect List")]
    public List<TrashEffect> effects = new List<TrashEffect>();

    [Header("Trigger Settings")]
    public bool triggerOnHit = true;
    public bool triggerOnDestroy = false;
    public bool triggerOnProximity = false;
    public float proximityRadius = 3f;
    public float proximityCheckInterval = 0.5f;

    [Header("Randomization")]
    public bool pickRandomEffect = false;
    public int randomEffectCount = 1;

    // Method untuk apply semua/randon effect
    public void ApplyEffects(GameObject target, GameObject source, Vector3 point, EffectTriggerType triggerType)
    {
        if (effects.Count == 0) return;

        List<TrashEffect> effectsToApply = new List<TrashEffect>();

        // Filter by trigger type
        foreach (var effect in effects)
        {
            if (effect != null && effect.triggerType == triggerType)
                effectsToApply.Add(effect);
        }

        if (effectsToApply.Count == 0) return;

        // Apply
        if (pickRandomEffect)
        {
            // Pick random
            for (int i = 0; i < randomEffectCount && i < effectsToApply.Count; i++)
            {
                int randomIndex = Random.Range(0, effectsToApply.Count);
                effectsToApply[randomIndex]?.ApplyEffect(target, source, point);
                effectsToApply.RemoveAt(randomIndex); // Avoid duplicate
            }
        }
        else
        {
            // Apply all
            foreach (var effect in effectsToApply)
            {
                effect?.ApplyEffect(target, source, point);
            }
        }
    }
}