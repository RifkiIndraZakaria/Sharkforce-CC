using UnityEngine;
using System.Collections;

public class AnchorChainHitbox : MonoBehaviour
{
    [SerializeField] private SpriteRenderer chainRenderer;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color attackableColor = Color.yellow;

    [Header("Audio")]
    [Tooltip("Suara saat player nge-dash tapi rantai sedang cooldown")]
    [SerializeField] private AudioClip armorHitSound;

    private Coroutine blinkCoroutine;

    // Cache referensi agar tidak FindAnyObjectByType di dalam physics callback
    private BossAttackAnchor cachedBossAnchor;

    private void Start()
    {
        cachedBossAnchor = FindAnyObjectByType<BossAttackAnchor>();
    }

    private void OnEnable()
    {
        blinkCoroutine = StartCoroutine(BlinkEffect());
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        DestructibleObject trash = other.GetComponent<DestructibleObject>();
        if (trash != null)
        {
            trash.DestroyInstantly();
            return;
        }

        PlayerDash dash = other.GetComponent<PlayerDash>();
        if (dash != null && dash.IsDashing)
        {
            // Gunakan cache - jika null, coba fallback sekali saja
            BossAttackAnchor bossAnchor = cachedBossAnchor != null
                ? cachedBossAnchor
                : (cachedBossAnchor = FindAnyObjectByType<BossAttackAnchor>());

            if (bossAnchor != null)
            {
                // Kirim sinyal hit ke BossAttackAnchor.
                // Jika return false, berarti serangan ditolak (karena cooldown / sudah putus)
                bool isHitAccepted = bossAnchor.OnChainDashed(
                    other.transform.position,
                    dash.DashDamage
                );

                if (!isHitAccepted)
                {
                    // Mainkan suara "Ting!" memantul dan getaran kecil
                    if (armorHitSound != null) SoundManager.Instance?.PlaySFX(armorHitSound);
                    CameraShake.Instance?.Shake(0.2f, 0.1f);
                }
            }

            // PENTING: Destroy(gameObject) dihapus dari sini!
            // Biarkan BossAttackAnchor yang menarik rantainya ketika sudah mencapai 3 hit.
        }
    }

    private IEnumerator BlinkEffect()
    {
        while (true)
        {
            float elapsed = 0f;
            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.5f;
                chainRenderer.color = Color.Lerp(normalColor, attackableColor, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.5f;
                chainRenderer.color = Color.Lerp(attackableColor, normalColor, t);
                yield return null;
            }
        }
    }

    private void OnDisable()
    {
        if (blinkCoroutine != null)
            StopCoroutine(blinkCoroutine);
    }
}
