using UnityEngine;

public class DeathExplosion : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float duration = 0.45f;
    [SerializeField] private ParticleSystem[] layers;

    private DeathExplosionPool owner;
    private float remainingTime;

    public float Duration => duration;

    public void Play(DeathExplosionPool pool, Vector3 position, float diameter,
        int sortingLayer, int sortingOrder)
    {
        owner = pool;
        remainingTime = duration;
        transform.SetPositionAndRotation(position, Quaternion.identity);
        transform.localScale = Vector3.one * diameter;
        gameObject.SetActive(true);

        for (int index = 0; index < layers.Length; index++)
        {
            ParticleSystem particles = layers[index];
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sortingLayerID = sortingLayer;
            renderer.sortingOrder = sortingOrder + index;
            particles.Play();
        }
    }

    private void Update()
    {
        remainingTime -= Time.deltaTime;
        if (remainingTime > 0f)
            return;

        foreach (ParticleSystem particles in layers)
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        owner.Release(this);
    }
}
