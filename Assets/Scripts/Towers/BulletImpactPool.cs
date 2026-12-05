using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class BulletImpactPool : MonoBehaviour
{
    private const int PrewarmCount = 8;
    private const int MaximumActive = 32;
    private static readonly Dictionary<(int, int), BulletImpactPool> Pools =
        new Dictionary<(int, int), BulletImpactPool>();

    private (int, int) key;
    private ObjectPool<BulletImpact> instances;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPools()
    {
        Pools.Clear();
    }

    public static BulletImpactPool For(BulletImpact prefab, Scene scene)
    {
        var poolKey = (prefab.GetInstanceID(), scene.handle);
        if (Pools.TryGetValue(poolKey, out BulletImpactPool existing) && existing != null)
            return existing;

        GameObject root = new GameObject("Impactos de balas (pool)");
        SceneManager.MoveGameObjectToScene(root, scene);
        BulletImpactPool pool = root.AddComponent<BulletImpactPool>();
        pool.key = poolKey;
        pool.instances = new ObjectPool<BulletImpact>(
            () => Instantiate(prefab, root.transform), null,
            impact => impact.gameObject.SetActive(false),
            impact => Destroy(impact.gameObject), true, PrewarmCount, MaximumActive);
        Pools[poolKey] = pool;

        BulletImpact[] warmup = new BulletImpact[PrewarmCount];
        for (int index = 0; index < warmup.Length; index++)
            warmup[index] = pool.instances.Get();
        foreach (BulletImpact impact in warmup)
            pool.instances.Release(impact);
        return pool;
    }

    public void Play(Vector3 position, Vector2 normal, int sortingLayer, int sortingOrder)
    {
        if (instances.CountActive >= MaximumActive)
            return;
        instances.Get().Play(this, position, normal, sortingLayer, sortingOrder);
    }

    public void Release(BulletImpact impact)
    {
        instances.Release(impact);
    }

    private void OnDestroy()
    {
        if (Pools.TryGetValue(key, out BulletImpactPool registered) && registered == this)
            Pools.Remove(key);
        instances?.Clear();
    }
}
