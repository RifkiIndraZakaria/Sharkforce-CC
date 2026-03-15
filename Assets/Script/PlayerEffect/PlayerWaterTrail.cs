using UnityEngine;

public class PlayerWaterTrail : MonoBehaviour
{
    [SerializeField] private ParticleSystem waterTrail;
    [SerializeField] private float minSpeedToEmit = 0.5f; // kecepatan minimum sebelum partikel muncul

    private PlayerFollowMouse movement;
    private ParticleSystem.EmissionModule emission;

    private void Awake()
    {
        movement = GetComponent<PlayerFollowMouse>();
        emission = waterTrail.emission;
    }

    private void Update()
    {
        Vector2 vel = movement.GetCurrentVelocity();
        float speed = vel.magnitude;

        if (speed > minSpeedToEmit)
        {
            // Aktifkan emisi
            emission.enabled = true;

            // Posisi partikel = belakang player (berlawanan arah velocity)
            Vector2 offset = -vel.normalized * 0.3f;
            waterTrail.transform.localPosition = new Vector3(offset.x, offset.y, 0f);

            // Arahkan partikel berlawanan dengan arah gerak
            // sehingga semburan terasa keluar dari belakang player
            Vector2 emitDirection = -vel.normalized;
            float angle = Mathf.Atan2(emitDirection.y, emitDirection.x) * Mathf.Rad2Deg;
            waterTrail.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            // Semakin cepat player bergerak, semakin banyak partikel
            var main = waterTrail.main;
            main.startSpeed = Mathf.Lerp(1f, 4f, speed / 6f);
            emission.rateOverTime = Mathf.Lerp(10f, 40f, speed / 6f);
        }
        else
        {
            // Nonaktifkan emisi saat diam
            emission.enabled = false;
        }
    }
}
