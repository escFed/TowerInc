using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class DeathExplosionPool : MonoBehaviour
{
    private const int PrewarmCount = 4;
    private const int MaximumActive = 16;
    private static readonly Dictionary<(int, int), DeathExplosionPool> Pools =
        new Dictionary<(int, int), DeathExplosionPool>();

    private (int, int) key;
    private ObjectPool<DeathExplosion> instances;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPools()
    {
        Pools.Clear();
    }

    public static DeathExplosionPool For(DeathExplosion prefab, Scene scene)
    {
        var poolKey = (prefab.GetInstanceID(), scene.handle);
        if (Pools.TryGetValue(poolKey, out DeathExplosionPool existing) && existing != null)
            return existing;

        GameObject root = new GameObject("Explosiones (pool)");
        SceneManager.MoveGameObjectToScene(root, scene);
        DeathExplosionPool pool = root.AddComponent<DeathExplosionPool>();
        pool.key = poolKey;
        pool.instances = new ObjectPool<DeathExplosion>(
            () => Instantiate(prefab, root.transform),
            null,
            explosion => explosion.gameObject.SetActive(false),
            explosion => Destroy(explosion.gameObject),
            true, PrewarmCount, MaximumActive);
        Pools[poolKey] = pool;

        DeathExplosion[] warmup = new DeathExplosion[PrewarmCount];
        for (int index = 0; index < warmup.Length; index++)
            warmup[index] = pool.instances.Get();
        foreach (DeathExplosion explosion in warmup)
            pool.instances.Release(explosion);

        return pool;
    }

    public void Play(Vector3 position, float diameter, int sortingLayer, int sortingOrder)
    {
        if (instances.CountActive >= MaximumActive)
            return;

        instances.Get().Play(this, position, diameter, sortingLayer, sortingOrder);
    }

    public void Release(DeathExplosion explosion)
    {
        instances.Release(explosion);
    }

    private void OnDestroy()
    {
        if (Pools.TryGetValue(key, out DeathExplosionPool registered) && registered == this)
            Pools.Remove(key);
        instances?.Clear();
    }
}
