using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth), typeof(SpriteRenderer))]
public class EnemyDeathEffect : MonoBehaviour
{
    [SerializeField] private DeathExplosion explosionPrefab;

    private EnemyHealth health;
    private SpriteRenderer spriteRenderer;
    private DeathExplosionPool pool;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (explosionPrefab != null)
            pool = DeathExplosionPool.For(explosionPrefab, gameObject.scene);
    }

    private void OnEnable()
    {
        health.Exited += HandleExited;
    }

    private void OnDisable()
    {
        health.Exited -= HandleExited;
    }

    private void HandleExited(EnemyHealth enemy, ExitReason reason)
    {
        if (reason != ExitReason.Killed || pool == null)
            return;

        float diameter = Mathf.Max(spriteRenderer.bounds.size.x, spriteRenderer.bounds.size.y);
        pool.Play(transform.position, Mathf.Max(0.1f, diameter),
            spriteRenderer.sortingLayerID, spriteRenderer.sortingOrder + 1);
    }
}
