using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class DestructibleObject : MonoBehaviour, IDamageable
{
    [Header("Data")]
    [SerializeField] private TrashObjectData data;

    [Header("Effect Data (Opsional - override dari TrashObjectData)")]
    [SerializeField] private TrashEffectData effectDataOverride;

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform visualTransform;
    [SerializeField] private Collider2D objectCollider;

    [Header("Impact Settings")]
    [SerializeField] private LayerMask trashLayerMask;
    [SerializeField] private float impactCooldown = 0.1f;
    [SerializeField] private bool debugImpact = false;

    [Header("Spawn Saat Hancur")]
    [SerializeField] private GameObject[] spawnTrashPrefabs;
    [SerializeField] private int spawnCount = 1;
    [SerializeField] private Vector2 spawnOffsetMin = new Vector2(-0.5f, -0.25f);
    [SerializeField] private Vector2 spawnOffsetMax = new Vector2(0.5f, 0.25f);

    [Header("Player Reward")]
    [SerializeField] private bool healPlayerOnDestroyedByPlayer = true;
    [SerializeField] private float healPerTrashHealth = 1f;

    // Properties
    private int currentHealth;
    public int CurrentHealth => currentHealth;
    public TrashObjectData Data => data;
    public TrashWeightClass WeightClass => data?.weightClass ?? TrashWeightClass.Normal;
    public float Mass => data?.mass ?? 1f;

    private TrashEffectData activeEffectData;
    private Coroutine proximityCoroutine;
    //private float lastEffectTime = -999f;

    private bool isDestroyed = false;
    private bool isInWater = false;
    private Vector2 startPosition;
    private Color originalColor;
    private Sprite originalSprite;
    private Coroutine shakeCoroutine;
    private Coroutine bubbleCoroutine;
    private GameObject activeBubbleParticle;
    private float lastImpactTime = -999f;
    private float originalGravity;
    private float originalLinearDamping;
    private GameObject lastAttacker;

    private void Awake()
    {
        currentHealth = data.maxHealth;
        startPosition = transform.position;

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (visualTransform == null) visualTransform = spriteRenderer?.transform;
        if (objectCollider == null) objectCollider = GetComponent<Collider2D>();

        rb.mass = data.mass;
        if (trashLayerMask == 0) trashLayerMask = LayerMask.GetMask("Trash");

        activeEffectData = effectDataOverride;

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            originalSprite = spriteRenderer.sprite;
        }

        if (rb != null)
        {
            originalGravity = rb.gravityScale;
            originalLinearDamping = rb.linearDamping;
            // Catatan: Jika Anda menggunakan Unity versi lama, gunakan rb.drag alih-alih linearDamping
        }
    }

    private void Start()
    {
        ApplyVisualVariations();

        if (activeEffectData != null && activeEffectData.triggerOnProximity)
        {
            proximityCoroutine = StartCoroutine(ProximityCheckRoutine());
        }
    }

    // ==============================
    // EFFECT SYSTEM - DIPERBAIKI
    // ==============================

    // Dipanggil saat player dash menabrak sampah
    public void OnPlayerHit(GameObject player, Vector3 hitPoint, int damage = 1)
    {
        ReceiveHit(new HitData(
            player,
            gameObject,
            damage,
            hitPoint,
            ((Vector2)transform.position - (Vector2)player.transform.position).normalized,
            HitSourceType.PlayerDash
        ));
    }

    public void ReceiveHit(HitData hitData)
    {
        // Apply OnHit effects
        if (activeEffectData != null && activeEffectData.triggerOnHit)
        {
            ApplyEffectsToPlayer(hitData.Attacker, hitData.HitPoint, EffectTriggerType.OnHit);
        }

        // Hitung arah pantulan (dari player ke object sampah)
        Vector2 knockbackDirection = hitData.Direction;
        if (knockbackDirection.sqrMagnitude <= 0.0001f && hitData.Attacker != null)
            knockbackDirection = ((Vector2)transform.position - (Vector2)hitData.Attacker.transform.position).normalized;

        // Pastikan jika dipukul dari bawah, object terbang ke atas.
        // Tambahkan sedikit bias ke atas agar efek terbangnya lebih memuaskan.
        knockbackDirection.y += 0.5f;
        knockbackDirection = knockbackDirection.normalized;

        // Besar tenaga dorongan (Anda bisa pindahkan variabel ini ke Inspector / TrashObjectData nantinya)
        float knockbackForce = 10f;

        // Jika sedang di air, dorongan sedikit diredam agar terasa realistis
        if (isInWater)
        {
            knockbackForce *= 0.8f;
        }

        // Lemparkan object!
        rb.AddForce(knockbackDirection * knockbackForce, ForceMode2D.Impulse);

        // Apply damage ke sampah
        TakeHit(hitData.Damage, hitData.Attacker);
    }

    // Method umum untuk apply effects
    private void ApplyEffectsToPlayer(GameObject player, Vector3 point, EffectTriggerType triggerType)
    {
        if (activeEffectData == null || activeEffectData.effects.Count == 0) return;

        // Filter effects by trigger type
        foreach (var effect in activeEffectData.effects)
        {
            if (effect == null) continue;
            if (effect.triggerType != triggerType) continue;

            // Gunakan ApplyWithCooldown untuk menghindari spam
            effect.ApplyWithCooldown(player, gameObject, point);
        }
    }

    private IEnumerator ProximityCheckRoutine()
    {
        var wait = new WaitForSeconds(activeEffectData.proximityCheckInterval);

        while (!isDestroyed)
        {
            yield return wait;

            // Cek player dalam radius
            Collider2D[] hits = Physics2D.OverlapCircleAll(
                transform.position,
                activeEffectData.proximityRadius,
                LayerMask.GetMask("Player")
            );

            foreach (var hit in hits)
            {
                if (hit.TryGetComponent<PlayerHealth>(out var playerHealth))
                {
                    if (!playerHealth.IsDead)
                    {
                        ApplyEffectsToPlayer(hit.gameObject, hit.transform.position, EffectTriggerType.OnProximity);
                    }
                }
            }
        }
    }

    // ==============================
    // HIT & DESTROY
    // ==============================

    public void TakeHit(int damageAmount, GameObject attacker = null)
    {
        if (isDestroyed) return;
        if (damageAmount <= 0) return;

        currentHealth -= damageAmount;

        // Efek visual
        StartCoroutine(FlashEffect());
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeEffect());

        if (data.hitParticlePrefab != null)
            Instantiate(data.hitParticlePrefab, transform.position, Quaternion.identity);

        SoundManager.Instance?.PlaySFX(data.hitSound);

        if (currentHealth <= 0)
        {
            lastAttacker = attacker;

            // Apply OnDestroy effects
            if (activeEffectData != null && activeEffectData.triggerOnDestroy && attacker != null)
            {
                ApplyEffectsToPlayer(attacker, transform.position, EffectTriggerType.OnDestroy);
            }

            DestroyObject(attacker);
        }
    }

    // ==============================
    // COLLISION & IMPACT (sama)
    // ==============================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (Time.time - lastImpactTime > impactCooldown)
            HandleCollision(collision);
    }

    private void HandleCollision(Collision2D collision)
    {
        if (isDestroyed) return;
        if (Time.time - lastImpactTime < impactCooldown) return;

        var otherDestructible = collision.gameObject.GetComponent<DestructibleObject>();
        if (otherDestructible == null) return;
        if (otherDestructible.isDestroyed) return;

        float impactForce = CalculateImpactForce(collision, otherDestructible);

        if (debugImpact)
            Debug.Log($"[Impact] {gameObject.name} vs {collision.gameObject.name} | Force: {impactForce:F2}");

        if (impactForce < data.minImpactVelocity) return;

        bool iAmAggressor = ShouldIBeAggressor(otherDestructible, collision);

        if (iAmAggressor && data.canDestroyOthers)
        {
            TryDestroyOther(otherDestructible, impactForce);
        }
        else if (!iAmAggressor && otherDestructible.data.canDestroyOthers)
        {
            // Other akan handle
        }
        else if (data.weightClass == otherDestructible.data.weightClass)
        {
            TakeImpactDamage(Mathf.FloorToInt(impactForce * 0.5f));
            otherDestructible.TakeImpactDamage(Mathf.FloorToInt(impactForce * 0.5f));
            lastImpactTime = Time.time;
        }
    }

    private float CalculateImpactForce(Collision2D collision, DestructibleObject other)
    {
        Vector2 relativeVelocity = rb.linearVelocity - other.rb.linearVelocity;
        float velocityMagnitude = relativeVelocity.magnitude;
        float massRatio = data.mass / (data.mass + other.data.mass);
        float impactForce = velocityMagnitude * massRatio * data.impactDamageMultiplier;

        Vector2 collisionNormal = collision.contacts[0].normal;
        float dotProduct = Mathf.Abs(Vector2.Dot(relativeVelocity.normalized, collisionNormal));
        impactForce *= (0.5f + dotProduct * 0.5f);

        return impactForce;
    }

    private bool ShouldIBeAggressor(DestructibleObject other, Collision2D collision)
    {
        int myWeightPriority = GetWeightPriority(data.weightClass);
        int otherWeightPriority = GetWeightPriority(other.data.weightClass);

        if (myWeightPriority != otherWeightPriority)
            return myWeightPriority > otherWeightPriority;

        if (Mathf.Abs(data.mass - other.data.mass) > 0.1f)
            return data.mass > other.data.mass;

        return rb.linearVelocity.sqrMagnitude > other.rb.linearVelocity.sqrMagnitude;
    }

    private int GetWeightPriority(TrashWeightClass weight)
    {
        return weight switch
        {
            TrashWeightClass.Light => 1,
            TrashWeightClass.Normal => 2,
            TrashWeightClass.Heavy => 3,
            TrashWeightClass.Massive => 4,
            _ => 2
        };
    }

    private void TryDestroyOther(DestructibleObject other, float impactForce)
    {
        if (!data.CanDestroy(other.WeightClass))
        {
            if (debugImpact)
                Debug.Log($"[Impact] {data.weightClass} cannot destroy {other.WeightClass}");
            return;
        }

        int damage = Mathf.Max(1, Mathf.FloorToInt(impactForce * data.impactDamageMultiplier));

        if (debugImpact)
            Debug.Log($"[Impact] {gameObject.name} dealing {damage} damage to {other.gameObject.name}");

        other.TakeImpactDamage(damage);

        SpawnImpactEffect(other.transform.position);

        if (data.impactSound != null)
            SoundManager.Instance?.PlaySFX(data.impactSound);

        CameraShake.Instance?.Shake(0.1f, 0.05f * impactForce);

        lastImpactTime = Time.time;
        StartCoroutine(ImpactPause());
    }

    private IEnumerator ImpactPause()
    {
        Time.timeScale = 0.3f;
        yield return new WaitForSecondsRealtime(0.05f);
        Time.timeScale = 1f;
    }

    private void SpawnImpactEffect(Vector3 position)
    {
        if (data.impactEffectPrefab != null)
            Instantiate(data.impactEffectPrefab, position, Quaternion.identity);

        if (data.hitParticlePrefab != null)
        {
            var particles = Instantiate(data.hitParticlePrefab, position, Quaternion.identity);
            if (particles.TryGetComponent<ParticleSystem>(out var ps))
            {
                var main = ps.main;
                main.startSpeed = 5f;
            }
        }
    }

    public void TakeImpactDamage(int damage)
    {
        if (isDestroyed) return;

        StartCoroutine(ImpactFlashEffect());
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ImpactShakeEffect());

        TakeHit(damage);
    }

    // ==============================
    // VISUAL VARIATIONS (sama)
    // ==============================

    private void ApplyVisualVariations()
    {
        if (data == null) return;
        ApplySpriteVariation();
        ApplyScaleVariation();
        ApplyRotationVariation();
        ApplyFlipVariation();
        ApplyColorVariation();
    }

    private void ApplySpriteVariation()
    {
        if (spriteRenderer == null) return;
        Sprite selectedSprite = data.GetRandomSprite();
        if (selectedSprite != null)
        {
            spriteRenderer.sprite = selectedSprite;
            originalSprite = selectedSprite;
        }
    }

    private void ApplyScaleVariation()
    {
        if (visualTransform == null) return;
        float randomScale = Random.Range(data.minScale, data.maxScale);
        float massScaleMultiplier = 1f + (data.mass - 1f) * 0.1f;
        visualTransform.localScale = Vector3.one * randomScale * massScaleMultiplier;
    }

    private void ApplyRotationVariation()
    {
        if (visualTransform == null) return;
        float randomRotation = Random.Range(data.minRotation, data.maxRotation);
        visualTransform.rotation = Quaternion.Euler(0f, 0f, randomRotation);
    }

    private void ApplyFlipVariation()
    {
        if (spriteRenderer == null) return;
        if (data.canFlipX && Random.value > 0.5f) spriteRenderer.flipX = true;
        if (data.canFlipY && Random.value > 0.5f) spriteRenderer.flipY = true;
    }

    private void ApplyColorVariation()
    {
        if (spriteRenderer == null || data.colorVariations.Count == 0) return;
        Color tint = data.GetRandomColorTint();
        spriteRenderer.color = Color.Lerp(Color.white, tint, data.colorTintStrength);
        originalColor = spriteRenderer.color;
    }

    // ==============================
    // WATER & DESTROY
    // ==============================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Water"))
        {
            isInWater = true;
            StartSinking();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Water"))
        {
            isInWater = false;
            StopSinking();
        }
    }

    public void DestroyInstantly()
    {
        if (isDestroyed) return;
        currentHealth = 0;
        DestroyObject(lastAttacker);
    }

    private void DestroyObject(GameObject destroyer = null)
    {
        TutorialManager.Instance?.ReportDestroyObject(data.objectName);
        if (isDestroyed) return;
        isDestroyed = true;

        if (bubbleCoroutine != null) StopCoroutine(bubbleCoroutine);
        if (activeBubbleParticle != null) Destroy(activeBubbleParticle);
        if (proximityCoroutine != null) StopCoroutine(proximityCoroutine);

        int scoreReward = data != null ? data.scoreValue : 10;
        GameManager.Instance?.AddTrash(data.objectName, scoreReward);
        RewardPlayerIfNeeded(destroyer);
        CameraShake.Instance?.Shake(data.shakeDuration, data.shakeMagnitude * 2f);

        if (data.destroyParticlePrefab != null)
            Instantiate(data.destroyParticlePrefab, transform.position, Quaternion.identity);

        SpawnReplacementTrash();

        SoundManager.Instance?.PlaySFX(data.destroySound);
        UnityEngine.Object.Destroy(gameObject);
    }

    private void RewardPlayerIfNeeded(GameObject destroyer)
    {
        if (!healPlayerOnDestroyedByPlayer || destroyer == null || data == null) return;

        PlayerHealth playerHealth = destroyer.GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = destroyer.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null || playerHealth.IsDead) return;

        float healAmount = Mathf.Max(0f, data.maxHealth * healPerTrashHealth);
        if (healAmount > 0f)
            playerHealth.Heal(healAmount);
    }

    private void SpawnReplacementTrash()
    {
        if (spawnTrashPrefabs == null || spawnTrashPrefabs.Length == 0) return;
        int totalSpawn = Mathf.Max(0, spawnCount);
        for (int i = 0; i < totalSpawn; i++)
        {
            GameObject prefab = spawnTrashPrefabs[Random.Range(0, spawnTrashPrefabs.Length)];
            if (prefab == null) continue;
            Vector3 offset = new Vector3(
                Random.Range(spawnOffsetMin.x, spawnOffsetMax.x),
                Random.Range(spawnOffsetMin.y, spawnOffsetMax.y),
                0f
            );
            Instantiate(prefab, transform.position + offset, Quaternion.identity);
        }
    }

    private IEnumerator FlashEffect()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(data.flashDuration);
        spriteRenderer.color = originalColor;
    }

    private IEnumerator ShakeEffect()
    {
        if (visualTransform == null) yield break;
        Vector3 originalPos = visualTransform.localPosition;
        float elapsed = 0f;
        while (elapsed < data.shakeDuration)
        {
            elapsed += Time.deltaTime;
            float x = Random.Range(-1f, 1f) * data.shakeMagnitude;
            float y = Random.Range(-1f, 1f) * data.shakeMagnitude;
            visualTransform.localPosition = originalPos + new Vector3(x, y, 0f);
            yield return null;
        }
        visualTransform.localPosition = originalPos;
    }

    private IEnumerator ImpactFlashEffect()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.05f);
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(0.05f);
        spriteRenderer.color = originalColor;
    }

    private IEnumerator ImpactShakeEffect()
    {
        if (visualTransform == null) yield break;
        Vector3 originalPos = visualTransform.localPosition;
        float elapsed = 0f;
        float duration = 0.2f;
        float magnitude = data.shakeMagnitude * 2f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;
            visualTransform.localPosition = originalPos + new Vector3(x, y, 0f);
            yield return null;
        }
        visualTransform.localPosition = originalPos;
    }

    private void StartSinking()
    {
        // Mengubah sifat physics menjadi seperti di dalam air
        rb.gravityScale = 0.2f; // Gravitasi kecil agar tenggelam perlahan
        rb.linearDamping = 3f;  // Hambatan air (drag) agar gerakan melambat natural

        if (data.bubbleParticlePrefab != null)
            bubbleCoroutine = StartCoroutine(SpawnBubbles());

        StartCoroutine(SinkMovementPhysics());
    }

    private void StopSinking()
    {
        // Kembalikan sifat physics seperti semula saat keluar air
        rb.gravityScale = originalGravity;
        rb.linearDamping = originalLinearDamping;

        if (bubbleCoroutine != null) StopCoroutine(bubbleCoroutine);
        if (activeBubbleParticle != null) Destroy(activeBubbleParticle);
    }

    // Ganti SinkMovement yang lama dengan ini
    private IEnumerator SinkMovementPhysics()
    {
        float elapsed = 0f;
        while (isInWater && !isDestroyed)
        {
            elapsed += Time.fixedDeltaTime;

            // Berikan gaya dorong menyamping (sway) secara halus menggunakan AddForce
            float swayForce = Mathf.Cos(elapsed * data.sinkFrequencyX) * data.sinkAmplitudeX;
            rb.AddForce(new Vector2(swayForce, 0f), ForceMode2D.Force);

            // Batasi kecepatan tenggelam maksimal (Terminal Velocity di air)
            if (rb.linearVelocity.y < -data.sinkSpeed)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -data.sinkSpeed);
            }

            // Gunakan WaitForFixedUpdate karena kita memanipulasi Physics
            yield return new WaitForFixedUpdate();
        }
    }

    private IEnumerator SpawnBubbles()
    {
        while (isInWater && !isDestroyed)
        {
            if (activeBubbleParticle != null) Destroy(activeBubbleParticle);
            Vector3 bubblePos = transform.position + new Vector3(Random.Range(-0.3f, 0.3f), 0.2f, 0f);
            activeBubbleParticle = Instantiate(data.bubbleParticlePrefab, bubblePos, Quaternion.identity);
            yield return new WaitForSeconds(Random.Range(1f, 2f));
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = GetWeightClassColor();
        Gizmos.DrawWireSphere(transform.position, 0.5f);

        if (activeEffectData != null && activeEffectData.triggerOnProximity)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, activeEffectData.proximityRadius);
        }

        if (data != null)
        {
            Gizmos.color = Color.yellow;
            Vector3 massIndicator = transform.position + Vector3.up * (0.5f + data.mass * 0.1f);
            Gizmos.DrawLine(transform.position, massIndicator);
            Gizmos.DrawSphere(massIndicator, 0.05f);
        }
        if (spriteRenderer != null && spriteRenderer.sprite != null)
        {
            Gizmos.color = Color.cyan;
            Bounds bounds = spriteRenderer.bounds;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }

    private Color GetWeightClassColor()
    {
        return data?.weightClass switch
        {
            TrashWeightClass.Light => Color.green,
            TrashWeightClass.Normal => Color.yellow,
            TrashWeightClass.Heavy => Color.red,
            TrashWeightClass.Massive => Color.magenta,
            _ => Color.white
        };
    }
}
