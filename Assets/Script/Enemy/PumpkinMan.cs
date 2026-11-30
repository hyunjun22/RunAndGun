using System.Collections;
using UnityEngine;

public sealed class PumpkinMan : Enemy
{
    [Header("Self-destruct")]
    [SerializeField, Min(0.1f)] float triggerDistance = 1.7f;
    [SerializeField, Min(0.1f)] float fuseDuration = 0.9f;
    [SerializeField, Min(0.1f)] float blastRadius = 2.15f;

    ObjectPoolingManager poolManager;
    SpriteRenderer blinkRenderer;
    bool isArmed;

    protected override void Awake()
    {
        base.Awake();
        blinkRenderer = GetComponent<SpriteRenderer>();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        isArmed = false;
        if (blinkRenderer != null)
            blinkRenderer.forceRenderingOff = false;
    }

    public void SetPoolManager(ObjectPoolingManager pool) => poolManager = pool;

    protected override void Act()
    {
        Vector2 offset = playerTransform.position - transform.position;
        Vector2 direction = offset.normalized;
        rb.linearVelocity = direction * moveSpeed;

        if (isArmed)
            return;

        float distance = offset.magnitude;
        if (distance > triggerDistance || !HasLineOfSight(direction, distance))
            return;

        isArmed = true;
        StartCoroutine(FlashAndExplode());
    }

    IEnumerator FlashAndExplode()
    {
        const int flashes = 3;
        float cycle = fuseDuration / flashes;
        var visibleTime = new WaitForSeconds(cycle * 2f / 3f);
        var hiddenTime = new WaitForSeconds(cycle / 3f);

        for (int flash = 0; flash < flashes; flash++)
        {
            blinkRenderer.forceRenderingOff = true;
            yield return hiddenTime;
            blinkRenderer.forceRenderingOff = false;
            yield return visibleTime;
        }

        if (poolManager == null)
            poolManager = FindFirstObjectByType<ObjectPoolingManager>();
        if (poolManager != null)
            poolManager.PlayPumpkinExplosion(transform.position);

        if (playerTransform != null && playerTransform.gameObject.activeInHierarchy)
        {
            Vector2 offset = playerTransform.position - transform.position;
            float distance = offset.magnitude;
            if (distance <= blastRadius && HasLineOfSight(offset.normalized, distance) &&
                playerTransform.TryGetComponent(out Player player))
            {
                player.TakeDamage(attackDamage);
            }
        }

        Die();
    }
}
