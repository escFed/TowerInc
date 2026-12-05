using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CoinRewardFeedback : MonoBehaviour
{
    private const int MaximumLabels = 24;

    [SerializeField] private GameManager gameManager;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private TextMeshProUGUI labelPrefab;
    [SerializeField] private DeathExplosion burstPrefab;
    [SerializeField, Min(0.1f)] private float labelDuration = 0.7f;
    [SerializeField, Min(0f)] private float rise = 0.7f;
    [SerializeField, Min(0.05f)] private float counterDuration = 0.25f;
    [SerializeField, Range(0f, 0.4f)] private float counterPop = 0.18f;
    [SerializeField] private Color rewardColor = new Color(1f, 0.78f, 0.25f);

    private TextMeshProUGUI[] labels;
    private CanvasGroup[] labelGroups;
    private Vector3[] origins;
    private float[] ages;
    private RectTransform labelRoot;
    private DeathExplosionPool burstPool;
    private Vector3 counterScale;
    private Color counterColor;
    private float counterAge;
    private bool counterPlaying;
    private int previousCoins;

    private void Awake()
    {
        if (gameManager == null || coinsText == null || canvas == null || worldCamera == null ||
            labelPrefab == null || burstPrefab == null || labelPrefab.GetComponent<CanvasGroup>() == null)
        {
            Debug.LogError("CoinRewardFeedback necesita GameManager, contador, Canvas, camara y prefabs.", this);
            enabled = false;
            return;
        }

        counterScale = coinsText.rectTransform.localScale;
        counterColor = coinsText.color;
        GameObject root = new GameObject("Recompensas de monedas", typeof(RectTransform));
        labelRoot = root.GetComponent<RectTransform>();
        labelRoot.SetParent(canvas.transform, false);
        // Debajo del HUD y de los paneles de resultado/tienda, encima del mundo.
        labelRoot.SetAsFirstSibling();
        labelRoot.anchorMin = Vector2.zero;
        labelRoot.anchorMax = Vector2.one;
        labelRoot.offsetMin = labelRoot.offsetMax = Vector2.zero;
        labels = new TextMeshProUGUI[MaximumLabels];
        labelGroups = new CanvasGroup[MaximumLabels];
        origins = new Vector3[MaximumLabels];
        ages = new float[MaximumLabels];
        for (int index = 0; index < labels.Length; index++)
        {
            labels[index] = Instantiate(labelPrefab, labelRoot);
            labelGroups[index] = labels[index].GetComponent<CanvasGroup>();
            labels[index].gameObject.SetActive(false);
        }
        burstPool = DeathExplosionPool.For(burstPrefab, gameObject.scene);
    }

    private void OnEnable()
    {
        if (gameManager == null || labels == null)
            return;
        previousCoins = gameManager.Coins;
        gameManager.CoinRewarded += HandleReward;
        gameManager.Changed += HandleChanged;
    }

    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.CoinRewarded -= HandleReward;
            gameManager.Changed -= HandleChanged;
        }
        RestoreUI();
    }

    private void OnDestroy()
    {
        if (labelRoot != null)
            Destroy(labelRoot.gameObject);
    }

    private void HandleChanged()
    {
        if (gameManager.Coins < previousCoins || gameManager.State == GameFlowState.Preparing)
            RestoreUI();
        previousCoins = gameManager.Coins;
    }

    private void HandleReward(Vector3 position)
    {
        counterAge = 0f;
        counterPlaying = true;
        ApplyCounter();
        burstPool.Play(position + Vector3.up * 0.25f, 0.75f, 0, 100);
        for (int index = 0; index < labels.Length; index++)
        {
            if (labels[index].gameObject.activeSelf)
                continue;
            origins[index] = position + Vector3.up * 0.38f;
            ages[index] = 0f;
            labels[index].gameObject.SetActive(true);
            ApplyLabel(index);
            break;
        }
    }

    private void LateUpdate()
    {
        if (labels == null)
            return;
        for (int index = 0; index < labels.Length; index++)
        {
            if (!labels[index].gameObject.activeSelf)
                continue;
            ages[index] += Time.deltaTime;
            if (ages[index] >= labelDuration)
                labels[index].gameObject.SetActive(false);
            else
                ApplyLabel(index);
        }
        if (!counterPlaying)
            return;
        counterAge += Time.deltaTime;
        if (counterAge >= counterDuration)
            RestoreCounter();
        else
            ApplyCounter();
    }

    private void ApplyLabel(int index)
    {
        float phase = Mathf.Clamp01(ages[index] / labelDuration);
        float motion = 1f - Mathf.Pow(1f - phase, 2f);
        Vector3 screen = worldCamera.WorldToScreenPoint(origins[index] + Vector3.up * (rise * motion));
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(labelRoot, screen, uiCamera, out Vector2 local);
        TextMeshProUGUI label = labels[index];
        label.rectTransform.anchoredPosition = local;
        float pop = Mathf.Sin(Mathf.Clamp01(phase / 0.3f) * Mathf.PI);
        label.rectTransform.localScale = Vector3.one * (1f + 0.15f * pop);
        label.color = rewardColor;
        labelGroups[index].alpha = screen.z <= 0f ? 0f :
            1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, phase));
    }

    private void ApplyCounter()
    {
        float phase = Mathf.Clamp01(counterAge / counterDuration);
        float pulse = Mathf.Sin(phase * Mathf.PI);
        coinsText.rectTransform.localScale = counterScale * (1f + counterPop * pulse);
        Color color = rewardColor;
        color.a = counterColor.a;
        coinsText.color = Color.Lerp(color, counterColor, phase);
    }

    private void RestoreCounter()
    {
        counterPlaying = false;
        if (coinsText == null || labels == null)
            return;
        coinsText.rectTransform.localScale = counterScale;
        coinsText.color = counterColor;
    }

    private void RestoreUI()
    {
        RestoreCounter();
        if (labels == null)
            return;
        foreach (TextMeshProUGUI label in labels)
            if (label != null)
                label.gameObject.SetActive(false);
    }
}
