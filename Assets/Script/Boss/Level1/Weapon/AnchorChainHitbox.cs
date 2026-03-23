using UnityEngine;

public class AnchorChainHitbox : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            // Cari BossAttackAnchor di scene
            FindAnyObjectByType<BossAttackAnchor>()?.OnChainDashed();
            Destroy(gameObject);
        }
    }
}