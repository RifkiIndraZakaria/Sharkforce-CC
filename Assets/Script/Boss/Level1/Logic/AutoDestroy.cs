using UnityEngine;

public class AutoDestroy : MonoBehaviour
{
    [Tooltip("Berapa detik sebelum GameObject ini dihancurkan.")]
    [SerializeField] private float lifetime = 6f;

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }
}
