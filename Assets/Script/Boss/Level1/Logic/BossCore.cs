using UnityEngine;
using UnityEngine.Events; // Tambahkan ini agar bisa menggunakan UnityEvent

public class BossCore : MonoBehaviour
{
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private float dashDamage = 30f;
    [SerializeField] private float normalDamage = 10f; // Sesuai kodemu sebelumnya
    [SerializeField] private bool isVulnerable = false;

    [Header("Events")]
    // Event ini akan muncul di Inspector untuk memanggil fungsi interupsi
    public UnityEvent onCoreInterrupted;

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
            // Berikan damage
            float dmg = isVulnerable ? dashDamage * 2f : dashDamage;
            bossHealth.TakeDamage(dmg);
            CameraShake.Instance?.Shake(0.3f, 0.2f);

            // --- JIKA SEDANG VULNERABLE (CHARGING), LAKUKAN INTERUPSI ---
            if (isVulnerable)
            {
                onCoreInterrupted?.Invoke();

                // (Opsional) Kembalikan status menjadi tidak vulnerable setelah diinterupsi
                isVulnerable = false;
            }
        }
    }
}