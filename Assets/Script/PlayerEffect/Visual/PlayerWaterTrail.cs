using UnityEngine;

public class PlayerWaterTrail : MonoBehaviour
{
    [SerializeField] private ParticleSystem waterTrail;
    [SerializeField] private float minSpeedToEmit = 0.5f;
    [SerializeField] private AudioClip sfxWaterBubble;
    [SerializeField] private float bubbleSoundInterval = 0.3f; // jeda antar suara

    private float bubbleSoundTimer = 0f;

    private PlayerFollowMouse movement;
    private PlayerWaterPhysics waterPhysics;
    private ParticleSystem.EmissionModule emission;
    private PlayerReferenceBinder referenceBinder;

    private void Awake()
    {
        referenceBinder = GetComponent<PlayerReferenceBinder>();
        movement = referenceBinder != null ? referenceBinder.PlayerFollowMouse : GetComponent<PlayerFollowMouse>();
        waterPhysics = referenceBinder != null ? referenceBinder.PlayerWaterPhysics : GetComponent<PlayerWaterPhysics>();
        if (waterTrail == null)
            waterTrail = referenceBinder != null
                ? referenceBinder.WaterTrailParticle
                : GetComponentInChildren<ParticleSystem>(true);

        if (waterTrail != null)
            emission = waterTrail.emission;
    }

    private void Update()
    {
        if (waterTrail == null || movement == null || waterPhysics == null)
            return;

        if (!waterPhysics.IsInWater)
        {
            emission.enabled = false;
            return;
        }

        Vector2 vel = movement.GetCurrentVelocity();
        float speed = vel.magnitude;

        if (speed > minSpeedToEmit)
        {
            emission.enabled = true;

            // Hapus localPosition override — posisi sudah diatur di Inspector
            // Hanya arahkan partikel berlawanan arah gerak
            float angle = Mathf.Atan2(-vel.y, -vel.x) * Mathf.Rad2Deg;
            waterTrail.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            // Intensitas partikel mengikuti kecepatan
            var main = waterTrail.main;
            main.startSpeed = Mathf.Lerp(1f, 4f, speed / 6f);
            emission.rateOverTime = Mathf.Lerp(10f, 40f, speed / 6f);
            HandleBubbleSound();
        }
        else
        {
            emission.enabled = false;
        }
    }

    private void HandleBubbleSound()
    {
        // Hanya play saat di air dan sedang bergerak
        if (!waterPhysics.IsInWater) return;

        Vector2 vel = movement.GetCurrentVelocity();
        float speed = vel.magnitude;

        if (speed < 0.5f) return; // tidak play saat diam

        // Hitung cooldown
        bubbleSoundTimer -= Time.deltaTime;
        if (bubbleSoundTimer > 0f) return;

        // Play dan reset timer
        SoundManager.Instance?.PlaySFX(sfxWaterBubble);
        bubbleSoundTimer = bubbleSoundInterval;
    }
}
