using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 9f;
    [SerializeField] private float hitDistance = 0.15f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField, Min(0f)] private float blastRadius;
    [SerializeField] private BulletImpact impactPrefab;
    [SerializeField] private MissileEffects missileEffects;

    private EnemyHealth target;
    private int damage;
    private float remainingLifetime;
    private float effectiveBlastRadius;
    private Vector3 lastDestination;
    private Vector2 firingDirection;
    private BulletImpactPool impactPool;

    public float BlastRadius => blastRadius;

    public void Initialize(EnemyHealth enemy, int attackDamage, float attackBlastRadius = -1f)
    {
        target = enemy;
        damage = Mathf.Max(0, attackDamage);
        effectiveBlastRadius = attackBlastRadius < 0f ? blastRadius : attackBlastRadius;
        remainingLifetime = lifetime;
        if (impactPrefab != null && impactPool == null)
            impactPool = BulletImpactPool.For(impactPrefab, gameObject.scene);
        if (enemy != null)
            lastDestination = enemy.transform.position;
        if (missileEffects != null)
            missileEffects.Begin();
    }

    public void Initialize(EnemyHealth enemy, int attackDamage, float attackBlastRadius,
        Vector2 direction)
    {
        Initialize(enemy, attackDamage, attackBlastRadius);
        firingDirection = direction.normalized;
        if (missileEffects != null)
            missileEffects.Face(firingDirection);
    }

    private void Update()
    {
        remainingLifetime -= Time.deltaTime;
        if (remainingLifetime <= 0)
        {
            if (effectiveBlastRadius > 0f)
                Explode(transform.position);
            Destroy(gameObject);
            return;
        }

        if (firingDirection.sqrMagnitude > 0f)
        {
            MoveAlongFiringDirection();
            return;
        }

        if (target != null && target.IsAlive)
            lastDestination = target.transform.position;
        else if (effectiveBlastRadius <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 destination = lastDestination;
        destination.z = transform.position.z;
        Vector2 incoming = (destination - transform.position).normalized;
        if (missileEffects != null)
            missileEffects.Face(incoming);
        transform.position = Vector3.MoveTowards(transform.position, destination, Mathf.Max(0.1f, speed) * Time.deltaTime);

        // MoveTowards no sobrepasa el objetivo, aun con proyectiles rapidos.
        if ((transform.position - destination).sqrMagnitude <= hitDistance * hitDistance)
        {
            if (effectiveBlastRadius > 0f)
                Explode(destination);
            else if (target != null && target.IsAlive)
            {
                Vector2 normal = incoming.sqrMagnitude > 0f ? -incoming : -(Vector2)transform.up;
                HitEnemy(target, SurfacePoint(target, normal), normal);
            }
            Destroy(gameObject);
        }
    }

    private void MoveAlongFiringDirection()
    {
        float distance = Mathf.Max(0.1f, speed) * Time.deltaTime;
        Vector2 position = transform.position;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(position, hitDistance,
            firingDirection, distance);
        foreach (RaycastHit2D hit in hits)
        {
            if (!hit.collider.TryGetComponent(out EnemyHealth enemy) || !enemy.IsAlive)
                continue;

            transform.position = new Vector3(hit.centroid.x, hit.centroid.y,
                transform.position.z);
            if (effectiveBlastRadius > 0f)
                Explode(hit.point);
            else
            {
                Vector2 normal = hit.normal.sqrMagnitude > 0f ? hit.normal : -firingDirection;
                Vector2 contact = hit.fraction > 0f ? hit.point : SurfacePoint(enemy, normal);
                HitEnemy(enemy, contact, normal);
            }
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(firingDirection * distance);
    }

    private void Explode(Vector2 position)
    {
        if (missileEffects != null)
            missileEffects.Detonate(new Vector3(position.x, position.y, transform.position.z), effectiveBlastRadius);
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, effectiveBlastRadius);
        HashSet<EnemyHealth> damaged = new HashSet<EnemyHealth>();
        foreach (Collider2D hit in hits)
        {
            if (hit.TryGetComponent(out EnemyHealth enemy) && damaged.Add(enemy))
                enemy.TakeDamage(damage);
        }
    }

    private void HitEnemy(EnemyHealth enemy, Vector2 contact, Vector2 normal)
    {
        if (impactPool != null && damage > 0)
        {
            SpriteRenderer renderer = enemy.GetComponent<SpriteRenderer>();
            int sortingLayer = renderer == null ? 0 : renderer.sortingLayerID;
            int sortingOrder = renderer == null ? 4 : renderer.sortingOrder + 2;
            // Capturar el contacto antes del dano: una baja puede retirar el enemigo.
            impactPool.Play(new Vector3(contact.x, contact.y, enemy.transform.position.z),
                normal, sortingLayer, sortingOrder);
        }
        enemy.TakeDamage(damage);
    }

    private static Vector2 SurfacePoint(EnemyHealth enemy, Vector2 normal)
    {
        Collider2D collider = enemy.GetComponent<Collider2D>();
        if (collider == null || !collider.enabled)
            return enemy.transform.position;
        Vector2 outside = (Vector2)collider.bounds.center + normal * (collider.bounds.extents.magnitude + 0.1f);
        return collider.ClosestPoint(outside);
    }
}
