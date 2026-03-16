using UnityEngine;

public class PlayerWaterTrail : MonoBehaviour
{
    [SerializeField] private ParticleSystem waterTrail;
    [SerializeField] private float minSpeedToEmit = 0.5f;

    private PlayerFollowMouse movement;
    private PlayerWaterPhysics waterPhysics;
    private ParticleSystem.EmissionModule emission;

    private void Awake()
    {
        movement = GetComponent<PlayerFollowMouse>();
        waterPhysics = GetComponent<PlayerWaterPhysics>();
        emission = waterTrail.emission;
    }

    private void Update()
    {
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
        }
        else
        {
            emission.enabled = false;
        }
    }
}
