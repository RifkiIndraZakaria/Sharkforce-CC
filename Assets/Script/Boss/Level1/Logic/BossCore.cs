using UnityEngine;

public class BossCore : MonoBehaviour
{
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private float dashDamage = 30f;
    [SerializeField] private float normalDamage = 10f;
    [SerializeField] private bool isVulnerable = false;

    // Dipanggil dari BossManager saat charging
    public void SetVulnerable(bool vulnerable)
    {
        isVulnerable = vulnerable;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash == null) return;

        if (dash.IsDashing)
        {
            // Damage besar saat dash ke core
            float dmg = isVulnerable ? dashDamage * 2f : dashDamage;
            bossHealth.TakeDamage(dmg);
            CameraShake.Instance?.Shake(0.3f, 0.2f);
        }
    }
}