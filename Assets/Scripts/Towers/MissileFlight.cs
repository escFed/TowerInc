using UnityEngine;

public class MissileFlight : MonoBehaviour
{
    [SerializeField] private ParticleSystem flame;
    [SerializeField] private ParticleSystem smoke;

    private MissileFlightPool owner;
    private Transform source;
    private Vector2 exhaustPosition;
    private bool fading;
    private float remainingTime;

    public void Follow(MissileFlightPool pool, Transform missile, Vector2 exhaust,
        SpriteRenderer sprite)
    {
        owner = pool;
        source = missile;
        exhaustPosition = exhaust;
        fading = false;
        UpdatePose();
        gameObject.SetActive(true);
        PlayLayer(flame, sprite);
        PlayLayer(smoke, sprite);
    }

    private static void PlayLayer(ParticleSystem system, SpriteRenderer sprite)
    {
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sortingLayerID = sprite == null ? 0 : sprite.sortingLayerID;
        renderer.sortingOrder = sprite == null ? 2 : sprite.sortingOrder - 1;
        system.Play();
    }

    public void Finish()
    {
        if (fading)
            return;
        UpdatePose();
        source = null;
        fading = true;
        remainingTime = smoke.main.startLifetime.constantMax;
        flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void LateUpdate()
    {
        if (!fading)
        {
            if (source != null && source.gameObject.activeInHierarchy)
                UpdatePose();
            else
                Finish();
            return;
        }
        remainingTime -= Time.deltaTime;
        if (remainingTime > 0f)
            return;
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        owner.Release(this);
    }

    private void UpdatePose()
    {
        if (source != null)
            transform.SetPositionAndRotation(source.TransformPoint(exhaustPosition), source.rotation);
    }
}
