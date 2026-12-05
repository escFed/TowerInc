using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BaseDamageFeedback : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private SpriteRenderer baseSprite;
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private GameObject effectPrefab;
    [SerializeField, Min(0.05f)] private float duration = 0.35f;
    [SerializeField, Range(0.1f, 1f)] private float coreDiameterRatio = 0.34f;
    [SerializeField] private Color counterColor = new Color(1f, 0.62f, 0.2f);
    [SerializeField, Range(0f, 0.3f)] private float counterPop = 0.12f;
    [SerializeField, Min(0f)] private float counterJump = 6f;

    private GameObject effect;
    private LineRenderer[] fractures;
    private Color[] fractureColors;
    private float[] fractureWidths;
    private Transform fractureRoot;
    private SpriteRenderer coreShade;
    private ParticleSystem shards;
    private RectTransform counter;
    private Vector3 originalScale;
    private Vector2 originalPosition;
    private Color originalColor;
    private int previousLives;
    private float elapsed;
    private bool playing;

    private void Awake()
    {
        if (gameManager == null || baseSprite == null || baseSprite.sprite == null ||
            livesText == null || effectPrefab == null)
        {
            Debug.LogError("BaseDamageFeedback necesita GameManager, base, contador y prefab del efecto.", this);
            enabled = false;
            return;
        }

        counter = livesText.rectTransform;
        originalScale = counter.localScale;
        originalPosition = counter.anchoredPosition;
        originalColor = livesText.color;
        effect = Instantiate(effectPrefab, baseSprite.transform);
        Bounds bounds = baseSprite.sprite.bounds;
        effect.transform.localPosition = bounds.center;
        effect.transform.localRotation = Quaternion.identity;
        effect.transform.localScale = Vector3.one *
            (Mathf.Min(bounds.size.x, bounds.size.y) * coreDiameterRatio);
        fractures = effect.GetComponentsInChildren<LineRenderer>(true);
        fractureColors = new Color[fractures.Length];
        fractureWidths = new float[fractures.Length];
        for (int index = 0; index < fractures.Length; index++)
        {
            LineRenderer line = fractures[index];
            fractureColors[index] = line.startColor;
            fractureWidths[index] = line.widthMultiplier;
            line.sortingLayerID = baseSprite.sortingLayerID;
            line.sortingOrder = baseSprite.sortingOrder + 2 + index;
        }
        fractureRoot = fractures.Length == 0 ? null : fractures[0].transform.parent;
        coreShade = effect.GetComponentInChildren<SpriteRenderer>(true);
        if (coreShade != null)
        {
            coreShade.sortingLayerID = baseSprite.sortingLayerID;
            coreShade.sortingOrder = baseSprite.sortingOrder + 1;
        }
        shards = effect.GetComponentInChildren<ParticleSystem>(true);
        if (shards != null)
        {
            ParticleSystemRenderer renderer = shards.GetComponent<ParticleSystemRenderer>();
            renderer.sortingLayerID = baseSprite.sortingLayerID;
            renderer.sortingOrder = baseSprite.sortingOrder + 2 + fractures.Length;
        }
        RestoreVisuals();
    }

    private void OnEnable()
    {
        if (gameManager == null)
            return;
        previousLives = gameManager.RemainingLives;
        gameManager.Changed += HandleChanged;
    }

    private void OnDisable()
    {
        if (gameManager != null)
            gameManager.Changed -= HandleChanged;
        RestoreVisuals();
    }

    private void HandleChanged()
    {
        int lives = gameManager.RemainingLives;
        if (lives < previousLives && effect != null)
        {
            elapsed = 0f;
            playing = true;
            effect.SetActive(true);
            if (shards != null)
            {
                shards.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                shards.Play();
            }
            ApplyFrame(0f);
        }
        else if (lives > previousLives)
        {
            // Preparar otro intento cancela el golpe, sin animar la recuperacion de vidas.
            RestoreVisuals();
        }
        previousLives = lives;
    }

    private void Update()
    {
        if (!playing)
            return;
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            RestoreVisuals();
            return;
        }
        ApplyFrame(elapsed / duration);
    }

    private void ApplyFrame(float phase)
    {
        float fade = 1f - phase;
        float pop = Mathf.Sin(phase * Mathf.PI);
        for (int index = 0; index < fractures.Length; index++)
        {
            Color color = fractureColors[index];
            color.a *= fade * fade;
            fractures[index].startColor = color;
            fractures[index].endColor = color;
            fractures[index].widthMultiplier = fractureWidths[index] * (0.7f + 0.3f * fade);
        }
        if (fractureRoot != null)
            fractureRoot.localScale = Vector3.one * (0.9f + 0.1f * pop);
        if (coreShade != null)
            coreShade.color = new Color(0.01f, 0.025f, 0.04f, 0.5f * fade);
        if (counter != null)
        {
            counter.localScale = originalScale * (1f + counterPop * pop);
            counter.anchoredPosition = originalPosition + Vector2.up * (counterJump * pop);
            livesText.color = Color.Lerp(counterColor, originalColor, phase);
        }
    }

    private void RestoreVisuals()
    {
        playing = false;
        if (shards != null)
            shards.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (effect != null)
            effect.SetActive(false);
        if (counter != null)
        {
            counter.localScale = originalScale;
            counter.anchoredPosition = originalPosition;
            livesText.color = originalColor;
        }
    }
}
