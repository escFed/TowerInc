using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TowerUpgradeVisual : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform popup;
    [SerializeField] private UnityEngine.UI.Image cardPulse;
    [SerializeField] private Outline cardBorder;
    [SerializeField] private Outline panelBorder;
    [SerializeField] private UnityEngine.UI.Image tower;
    [SerializeField] private UnityEngine.UI.Image scan;
    [SerializeField] private UnityEngine.UI.Image[] rings;
    [SerializeField] private UnityEngine.UI.Image[] sparks;
    [SerializeField] private TMP_Text headline;
    [SerializeField] private TMP_Text description;
    [SerializeField, Min(0.1f)] private float upgradeDuration = 0.55f;
    [SerializeField, Min(0.1f)] private float evolutionDuration = 0.85f;

    private Color accent;
    private float elapsed;
    private float duration;
    private bool evolution;

    public void Play(RectTransform anchor, List<RectTransform> cards, Color color, Sprite sprite, string title, string detail, bool evolved)
    {
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        accent = color;
        evolution = evolved;
        elapsed = 0;
        duration = evolution ? evolutionDuration : upgradeDuration;
        tower.sprite = sprite;
        headline.text = title;
        description.text = detail;
        headline.color = Color.Lerp(accent, new Color(1f, 0.97f, 0.84f), 0.25f);
        panelBorder.effectColor = WithAlpha(accent, 0.85f);
        RectTransform root = (RectTransform)transform;
        Vector3 point = root.InverseTransformPoint(anchor.position);
        Vector3 ratio = anchor.lossyScale;
        ratio.x /= root.lossyScale.x;
        ratio.y /= root.lossyScale.y;
        cardPulse.rectTransform.localPosition = new Vector3(point.x, point.y, 0);
        cardPulse.rectTransform.sizeDelta = Vector2.Scale(anchor.rect.size, new Vector2(ratio.x, ratio.y)) + Vector2.one * 8;
        PositionPreview(root, point, cards);
        ApplyFrame();
    }

    private void PositionPreview(RectTransform root, Vector2 point, List<RectTransform> cards)
    {
        Vector2 half = popup.rect.size * 0.55f;
        Vector2 gap = cardPulse.rectTransform.sizeDelta * 0.5f + half + Vector2.one * 18;
        Vector2 best = point;
        float bestOverlap = float.PositiveInfinity;
        // Ocho posiciones cercanas; elegir la que menos tape las tarjetas del arbol.
        for (int index = 0; index < 8; index++)
        {
            Vector2 direction = index == 0 ? Vector2.right : index == 1 ? Vector2.left :
                index == 2 ? Vector2.down : index == 3 ? Vector2.up :
                new Vector2(index < 6 ? 1 : -1, index % 2 == 0 ? -1 : 1);
            Vector2 candidate = point + Vector2.Scale(direction, gap);
            candidate.x = Mathf.Clamp(candidate.x, root.rect.xMin + half.x + 12, root.rect.xMax - half.x - 12);
            candidate.y = Mathf.Clamp(candidate.y, root.rect.yMin + half.y + 20, root.rect.yMax - half.y - 20);
            Rect area = new Rect(candidate - half, half * 2);
            float overlap = 0;
            foreach (RectTransform card in cards)
            {
                Vector2 center = root.InverseTransformPoint(card.position);
                Vector2 size = Vector2.Scale(card.rect.size, new Vector2(card.lossyScale.x / root.lossyScale.x,
                    card.lossyScale.y / root.lossyScale.y));
                Rect bounds = new Rect(center - size * 0.5f, size);
                overlap += Mathf.Max(0, Mathf.Min(area.xMax, bounds.xMax) - Mathf.Max(area.xMin, bounds.xMin)) *
                    Mathf.Max(0, Mathf.Min(area.yMax, bounds.yMax) - Mathf.Max(area.yMin, bounds.yMin));
            }
            if (overlap >= bestOverlap) continue;
            bestOverlap = overlap;
            best = candidate;
            if (overlap == 0) break;
        }
        popup.localPosition = new Vector3(best.x, best.y, 0);
    }

    private void LateUpdate()
    {
        if (transform.GetSiblingIndex() != transform.parent.childCount - 1)
            transform.SetAsLastSibling();
        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= duration)
            Hide();
        else
            ApplyFrame();
    }

    public void Hide()
    {
        group.alpha = 0;
        gameObject.SetActive(false);
    }

    private void ApplyFrame()
    {
        float phase = Mathf.Clamp01(elapsed / duration);
        float ease = 1f - Mathf.Pow(1f - phase, 3f);
        float fade = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1, phase));
        group.alpha = fade;
        popup.localScale = Vector3.one * (0.94f + 0.06f * ease + 0.05f * Mathf.Sin(phase * Mathf.PI));
        cardPulse.color = WithAlpha(accent, 0.12f * (1f - phase));
        cardBorder.effectColor = WithAlpha(accent, 0.95f * (1f - phase));
        cardPulse.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(phase * Mathf.PI));
        scan.color = WithAlpha(Color.Lerp(accent, Color.white, 0.45f), Mathf.Sin(phase * Mathf.PI) * 0.65f);
        scan.rectTransform.anchoredPosition = Vector2.up * Mathf.Lerp(-50, 50, ease);
        for (int index = 0; index < rings.Length; index++)
        {
            rings[index].gameObject.SetActive(index == 0 || evolution);
            rings[index].rectTransform.localScale = Vector3.one * (0.45f + ease * (index == 0 ? 1.1f : 1.45f));
            rings[index].color = WithAlpha(accent, (index == 0 ? 0.8f : 0.45f) * (1f - phase));
        }
        for (int index = 0; index < sparks.Length; index++)
        {
            float angle = index * Mathf.PI * 2 / sparks.Length + (evolution ? phase * 0.7f : 0);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            sparks[index].rectTransform.anchoredPosition = direction * Mathf.Lerp(36, evolution ? 80 : 65, ease);
            sparks[index].rectTransform.localScale = Vector3.one * (1f - phase) * (evolution ? 1.4f : 1f);
            sparks[index].color = WithAlpha(Color.Lerp(accent, Color.white, 0.35f), 1f - phase);
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}

