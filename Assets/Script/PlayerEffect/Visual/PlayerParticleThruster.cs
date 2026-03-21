using UnityEngine;

public class PlayerParticleThruster : MonoBehaviour
{
    private Transform parent;
    private Vector3 initialScale;

    private void Awake()
    {
        parent = transform.parent;
        initialScale = transform.localScale;
    }

    private void LateUpdate()
    {
        // Koreksi scale supaya tidak terpengaruh mirror parent
        // Kalau parent scale X = -1, set localScale X = -1 untuk cancel
        float correctedX = initialScale.x / parent.lossyScale.x;
        float correctedY = initialScale.y / parent.lossyScale.y;

        transform.localScale = new Vector3(correctedX, correctedY, initialScale.z);
    }
}
