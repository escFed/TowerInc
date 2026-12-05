using UnityEngine;

[DisallowMultipleComponent]
public class MissileEffects : MonoBehaviour
{
    [SerializeField] private MissileFlight flightPrefab;
    [SerializeField] private DeathExplosion explosionPrefab;
    [SerializeField] private Vector2 exhaustPosition;

    private MissileFlight flight;
    private DeathExplosionPool explosionPool;
    private bool detonated;
    private SpriteRenderer sprite;

    public void Begin()
    {
        EndFlight();
        detonated = false;
        sprite = GetComponent<SpriteRenderer>();
        if (explosionPrefab != null)
            explosionPool = DeathExplosionPool.For(explosionPrefab, gameObject.scene);
        if (flightPrefab != null)
            flight = MissileFlightPool.For(flightPrefab, gameObject.scene)
                .Follow(transform, exhaustPosition, sprite);
    }

    public void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0f)
            transform.up = direction;
    }

    public void Detonate(Vector3 position, float radius)
    {
        if (detonated)
            return;
        detonated = true;
        EndFlight();
        if (explosionPool != null && radius > 0f)
            explosionPool.Play(position, radius * 2f,
                sprite == null ? 0 : sprite.sortingLayerID,
                sprite == null ? 4 : sprite.sortingOrder + 1);
    }

    private void EndFlight()
    {
        if (flight != null)
            flight.Finish();
        flight = null;
    }

    private void OnDisable() => EndFlight();
}
