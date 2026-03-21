using UnityEngine;

public class WaterAreaEffect : MonoBehaviour
{

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerWaterPhysics player = other.GetComponent<PlayerWaterPhysics>();
        if (player != null)
            player.EnterWater();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerWaterPhysics player = other.GetComponent<PlayerWaterPhysics>();
        if (player != null)
            player.ExitWater();
    }
}
