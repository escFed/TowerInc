using UnityEngine;

[DisallowMultipleComponent]
public sealed class TowerRecoil : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField, Min(0f)] private float distance = 0.1f;
    [SerializeField, Min(0.01f)] private float recoveryDuration = 0.18f;

    private Vector3 restPosition;
    private float shotTime;
    private bool initialized;
    private bool recovering;

    private void Awake()
    {
        if (visualRoot == null || visualRoot == transform || !visualRoot.IsChildOf(transform))
            return;

        restPosition = visualRoot.localPosition;
        initialized = true;
    }

    public void Kick()
    {
        if (!isActiveAndEnabled || !initialized || visualRoot == null || Time.timeScale <= 0f)
            return;

        // Una rafaga reinicia el recorrido: nunca acumula desplazamiento entre disparos.
        shotTime = Time.time;
        recovering = true;
        visualRoot.localPosition = restPosition + Vector3.down * distance;
    }

    private void LateUpdate()
    {
        if (!recovering || visualRoot == null)
            return;

        float progress = Mathf.Clamp01((Time.time - shotTime) / Mathf.Max(0.01f, recoveryDuration));
        visualRoot.localPosition = restPosition + Vector3.down *
            (distance * Mathf.SmoothStep(1f, 0f, progress));
        if (progress >= 1f)
            ResetPose();
    }

    public void ResetPose()
    {
        recovering = false;
        if (initialized && visualRoot != null)
            visualRoot.localPosition = restPosition;
    }

    private void OnDisable()
    {
        ResetPose();
    }
}
