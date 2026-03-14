using UnityEngine;

public class ParallaxBackground : MonoBehaviour
{
    [SerializeField] private float parallaxMultiplier = 0.1f;
    [SerializeField] private bool lockY = true; // kebanyakan game 2D tidak perlu parallax vertikal

    private Vector2 lastCameraPosition;
    private Transform cam;

    private void Start()
    {
        cam = Camera.main.transform;
        lastCameraPosition = cam.position;
    }

    private void LateUpdate()
    {
        Vector2 newCameraPosition = cam.position;
        Vector2 delta = newCameraPosition - lastCameraPosition;

        float moveX = delta.x * parallaxMultiplier;
        float moveY = lockY ? 0f : delta.y * parallaxMultiplier;

        transform.position += new Vector3(moveX, moveY, 0f);
        lastCameraPosition = newCameraPosition;
    }
}
