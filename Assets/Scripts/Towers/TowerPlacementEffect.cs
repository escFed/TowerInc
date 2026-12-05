using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TowerPlacement))]
public sealed class TowerPlacementEffect : MonoBehaviour
{
    [SerializeField] private DeathExplosion effectPrefab;

    private TowerPlacement placement;
    private DeathExplosionPool pool;

    private void Awake()
    {
        placement = GetComponent<TowerPlacement>();
        if (effectPrefab != null)
            pool = DeathExplosionPool.For(effectPrefab, gameObject.scene);
    }

    private void OnEnable()
    {
        placement.TowerPlaced += HandleTowerPlaced;
    }

    private void OnDisable()
    {
        placement.TowerPlaced -= HandleTowerPlaced;
    }

    private void HandleTowerPlaced(TowerController tower, int towerIndex)
    {
        if (pool == null || tower == null || tower.VisualRenderer == null)
            return;

        SpriteRenderer sprite = tower.VisualRenderer;

        // El ancho menor aproxima la base sin alargar el anillo por los canones.
        float diameter = Mathf.Max(0.1f, Mathf.Min(sprite.bounds.size.x, sprite.bounds.size.y));
        Vector3 position = sprite.bounds.center;
        position.y = sprite.bounds.min.y + diameter * 0.5f;
        position.z = tower.transform.position.z;
        // Las tres capas quedan sobre el suelo y debajo del sprite de la torre.
        pool.Play(position, diameter,
            sprite.sortingLayerID, sprite.sortingOrder - 3);
    }
}
