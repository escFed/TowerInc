using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class MissileFlightPool : MonoBehaviour
{
    private const int PrewarmCount = 4;
    private const int MaximumActive = 32;
    private static readonly Dictionary<(int, int), MissileFlightPool> Pools =
        new Dictionary<(int, int), MissileFlightPool>();
    private (int, int) key;
    private ObjectPool<MissileFlight> instances;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPools() => Pools.Clear();

    public static MissileFlightPool For(MissileFlight prefab, Scene scene)
    {
        var poolKey = (prefab.GetInstanceID(), scene.handle);
        if (Pools.TryGetValue(poolKey, out MissileFlightPool existing) && existing != null)
            return existing;
        GameObject root = new GameObject("Propulsores de misiles (pool)");
        SceneManager.MoveGameObjectToScene(root, scene);
        MissileFlightPool pool = root.AddComponent<MissileFlightPool>();
        pool.key = poolKey;
        pool.instances = new ObjectPool<MissileFlight>(
            () => Instantiate(prefab, root.transform), null,
            flight => flight.gameObject.SetActive(false), flight => Destroy(flight.gameObject),
            true, PrewarmCount, MaximumActive);
        Pools[poolKey] = pool;
        MissileFlight[] warmup = new MissileFlight[PrewarmCount];
        for (int index = 0; index < warmup.Length; index++)
            warmup[index] = pool.instances.Get();
        foreach (MissileFlight flight in warmup)
            pool.instances.Release(flight);
        return pool;
    }

    public MissileFlight Follow(Transform missile, Vector2 exhaust, SpriteRenderer sprite)
    {
        if (instances.CountActive >= MaximumActive)
            return null;
        MissileFlight flight = instances.Get();
        flight.Follow(this, missile, exhaust, sprite);
        return flight;
    }

    public void Release(MissileFlight flight) => instances.Release(flight);

    private void OnDestroy()
    {
        if (Pools.TryGetValue(key, out MissileFlightPool registered) && registered == this)
            Pools.Remove(key);
        instances?.Clear();
    }
}
