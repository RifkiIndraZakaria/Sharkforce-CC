using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class BossVisual : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private SpriteRenderer hullRenderer;
    [SerializeField] private SpriteRenderer craneRenderer;
    [SerializeField] private SpriteRenderer coreRenderer;

    [Header("Damaged Sprites")]
    [SerializeField] private Sprite hullDamagedSprite;
    [SerializeField] private Sprite craneDestroyedSprite;

    [Header("Core Glow")]
    [SerializeField] private Light2D coreLight;
    [SerializeField] private float glowMinIntensity = 0.5f;
    [SerializeField] private float glowMaxIntensity = 2f;
    [SerializeField] private float glowSpeed = 2f;

    [Header("Particles")]
    [SerializeField] private ParticleSystem smokeParticle;
    [SerializeField] private ParticleSystem thrusterFire;

    private float glowTimer = 0f;

    private void Start()
    {
        smokeParticle?.Play();
        thrusterFire?.Play();
    }

    private void Update()
    {
        // Core berdenyut terang
        if (coreLight != null)
        {
            glowTimer += Time.deltaTime * glowSpeed;
            float t = (Mathf.Sin(glowTimer) + 1f) / 2f;
            coreLight.intensity = Mathf.Lerp(glowMinIntensity,
                                    glowMaxIntensity, t);
        }
    }

    // Hancurkan crane secara visual
    public void DestroyCrane()
    {
        if (craneRenderer != null && craneDestroyedSprite != null)
            craneRenderer.sprite = craneDestroyedSprite;
    }

    // Visual damage pada hull
    public void SetHullDamaged()
    {
        if (hullRenderer != null && hullDamagedSprite != null)
            hullRenderer.sprite = hullDamagedSprite;
    }

    // Flash saat terkena damage
    public IEnumerator FlashDamage()
    {
        SpriteRenderer[] renderers =
            GetComponentsInChildren<SpriteRenderer>();
        Color[] originals = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
            originals[i] = renderers[i].color;

        for (int f = 0; f < 2; f++)
        {
            foreach (var r in renderers)
                r.color = Color.white;
            yield return new WaitForSeconds(0.08f);

            for (int i = 0; i < renderers.Length; i++)
                renderers[i].color = originals[i];
            yield return new WaitForSeconds(0.08f);
        }
    }

    // Core charging untuk shockwave
    public IEnumerator CoreCharging(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (coreLight != null)
                coreLight.intensity = Mathf.Lerp(glowMaxIntensity,
                                      glowMaxIntensity * 4f, t);
            yield return null;
        }
    }
}