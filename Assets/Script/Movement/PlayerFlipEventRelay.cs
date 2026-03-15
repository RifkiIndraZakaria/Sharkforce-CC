using UnityEngine;

public class PlayerFlipEventRelay : MonoBehaviour
{
    private PlayerAnimator playerAnimator;

    private void Awake()
    {
        // Cari PlayerAnimator di parent (GameObject Player)
        playerAnimator = GetComponentInParent<PlayerAnimator>();
    }

    // Fungsi ini yang dipanggil Animation Event
    public void OnFlipFinished()
    {
        playerAnimator.OnFlipFinished();
    }
}
