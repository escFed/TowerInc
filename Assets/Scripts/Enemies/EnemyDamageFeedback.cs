using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth), typeof(SpriteRenderer))]
public sealed class EnemyDamageFeedback : MonoBehaviour
{
    [SerializeField] private ParticleSystem smoke;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private ParticleSystem energyLeak;
    [SerializeField, Range(0.05f, 0.95f)] private float damagedHealthRatio = 0.5f;
    [SerializeField, Range(0.01f, 0.5f)] private float criticalHealthRatio = 0.25f;
    [SerializeField, Min(0f)] private float smokeRate = 4f;
    [SerializeField, Min(0f)] private float sparkRate = 3f;
    [SerializeField, Min(0f)] private float energyRate;
    [SerializeField, Range(1f, 3f)] private float criticalMultiplier = 1.6f;

    private EnemyHealth health;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        if (smoke == null || sparks == null || energyLeak == null)
        {
            Debug.LogError("EnemyDamageFeedback necesita sus tres emisores de dano.", this);
            enabled = false;
            return;
        }
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        ConfigureSorting(smoke, sprite, 1);
        ConfigureSorting(energyLeak, sprite, 2);
        ConfigureSorting(sparks, sprite, 3);
    }

    private void OnEnable()
    {
        if (health == null || smoke == null || sparks == null || energyLeak == null)
            return;
        health.Damaged += Refresh;
        health.Exited += HandleExited;
        Refresh();
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Damaged -= Refresh;
            health.Exited -= HandleExited;
        }
        Clear();
    }

    private void Refresh()
    {
        float ratio = health.CurrentHealth / (float)Mathf.Max(1, health.MaxHealth);
        if (!health.IsAlive || ratio > damagedHealthRatio)
        {
            Clear();
            return;
        }
        float intensity = Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(damagedHealthRatio, 0f, ratio));
        if (ratio <= Mathf.Min(criticalHealthRatio, damagedHealthRatio))
            intensity *= criticalMultiplier;
        SetRate(smoke, smokeRate * intensity);
        SetRate(sparks, sparkRate * intensity);
        SetRate(energyLeak, energyRate * intensity);
    }

    private void HandleExited(EnemyHealth enemy, ExitReason reason) => Clear();

    private void Clear()
    {
        Stop(smoke);
        Stop(sparks);
        Stop(energyLeak);
    }

    private static void SetRate(ParticleSystem particles, float rate)
    {
        if (rate <= 0f)
        {
            Stop(particles);
            return;
        }
        var emission = particles.emission;
        emission.rateOverTime = rate;
        if (particles.isPlaying)
            return;
        particles.Play(false);
        particles.Emit(1);
    }

    private static void Stop(ParticleSystem particles)
    {
        if (particles == null)
            return;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static void ConfigureSorting(ParticleSystem particles, SpriteRenderer sprite, int offset)
    {
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerID = sprite.sortingLayerID;
        renderer.sortingOrder = sprite.sortingOrder + offset;
    }
}
