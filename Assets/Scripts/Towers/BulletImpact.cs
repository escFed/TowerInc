using UnityEngine;

public class BulletImpact : MonoBehaviour
{
    [SerializeField, Min(0.02f)] private float duration = 0.12f;
    [SerializeField] private ParticleSystem[] layers;

    private ParticleSystemRenderer[] renderers;
    private BulletImpactPool owner;
    private float remainingTime;

    public float Duration => duration;

    private void Awake()
    {
        renderers = new ParticleSystemRenderer[layers.Length];
        for (int index = 0; index < layers.Length; index++)
            renderers[index] = layers[index].GetComponent<ParticleSystemRenderer>();
    }

    public void Play(BulletImpactPool pool, Vector3 position, Vector2 normal,
        int sortingLayer, int sortingOrder)
    {
        owner = pool;
        remainingTime = duration;
        float angle = Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg - 90f;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        gameObject.SetActive(true);

        for (int index = 0; index < layers.Length; index++)
        {
            layers[index].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            renderers[index].sortingLayerID = sortingLayer;
            renderers[index].sortingOrder = sortingOrder + index;
            layers[index].Play();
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
