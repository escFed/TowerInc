using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ParticleSystem))]
public class TowerMuzzleFlash : MonoBehaviour
{
    private ParticleSystem particles;
    private ParticleSystemRenderer particleRenderer;

    public float Duration => particles.main.startLifetime.constantMax;

    private void Awake()
    {
        particles = GetComponent<ParticleSystem>();
        particleRenderer = GetComponent<ParticleSystemRenderer>();
    }

    public void Emit(Vector3 worldOrigin, SpriteRenderer towerRenderer)
    {
        if (!isActiveAndEnabled)
            return;

        if (towerRenderer != null)
        {
            particleRenderer.sortingLayerID = towerRenderer.sortingLayerID;
            particleRenderer.sortingOrder = towerRenderer.sortingOrder + 1;
        }
        if (!particles.isPlaying)
            particles.Play();

        // Un sistema local por torre mantiene el fogonazo unido a la boca del arma.
        ParticleSystem.EmitParams emission = new ParticleSystem.EmitParams
        {
            position = transform.InverseTransformPoint(worldOrigin),
            velocity = Vector3.zero,
            rotation = 0f,
            applyShapeToPosition = false
        };
        particles.Emit(emission, 1);
    }

    public void Clear()
    {
        if (particles != null)
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void OnDisable()
    {
        Clear();
    }
}
