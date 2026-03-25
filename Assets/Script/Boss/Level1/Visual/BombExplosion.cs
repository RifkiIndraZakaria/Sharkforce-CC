using UnityEngine;

public class BombExplosion : MonoBehaviour
{
    [SerializeField] private float lifetime = 3f;

    private void Start()
    {
        // Hancurkan prefab setelah sekian detik agar tidak menumpuk di memori
        Destroy(gameObject, lifetime);

        // Panggil Camera Shake milikmu di sini!
        CameraShake.Instance?.Shake(0.6f, 2f);

        // Panggil suara ledakan air (muffled explosion)
        // SoundManager.Instance?.PlaySFX(underwaterExplosionSound);
    }
}
