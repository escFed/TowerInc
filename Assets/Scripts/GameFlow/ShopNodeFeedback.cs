using System;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class ShopNodeFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private UnityEngine.UI.Image frame;
    [SerializeField] private UnityEngine.UI.Image glow;
    [SerializeField, Min(0.05f)] private float transitionDuration = 0.14f;
    [SerializeField, Min(0.1f)] private float pulseDuration = 0.6f;
    [SerializeField, Range(0f, 1f)] private float glowIntensity = 0.34f;
    private Color accent = Color.cyan;
    private bool revealed;
    private bool chosen;
    private bool hovered;
    private bool focused;
    private float highlight;
    private float pulse;
    private Action onFocus;

    public void Bind(Action select) => onFocus = select;

    public void SetPresentation(bool isRevealed, bool isSelected, Color color)
    {
        if (isRevealed && !revealed && Application.isPlaying) Pulse();
        revealed = isRevealed;
        chosen = isSelected;
        accent = color;
        Paint();
    }

    public void Pulse() => pulse = pulseDuration;
    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;
    public void OnSelect(BaseEventData eventData) { focused = true; onFocus?.Invoke(); }
    public void OnDeselect(BaseEventData eventData) => focused = false;

    private void OnDisable()
    {
        hovered = focused = false;
        pulse = highlight = 0;
    }

    private void Update()
    {
        float target = chosen || (revealed && (hovered || focused)) ? 1 : 0;
        float next = Mathf.MoveTowards(highlight, target, Time.unscaledDeltaTime / transitionDuration);
        if (Mathf.Approximately(next, highlight) && pulse <= 0) return;
        highlight = next;
        pulse = Mathf.Max(0, pulse - Time.unscaledDeltaTime);
        Paint();
    }

    private void Paint()
    {
        if (frame == null || glow == null) return;
        float burst = pulse <= 0 ? 0 : Mathf.Sin((1 - pulse / pulseDuration) * Mathf.PI);
        Color color = revealed ? accent : new Color(0.43f, 0.48f, 0.51f);
        frame.color = Color.Lerp(color, Color.white, burst * 0.35f);
        Color halo = color;
        halo.a = revealed ? glowIntensity * (highlight + burst) : 0;
        glow.color = halo;
        // Feedback changes only color and opacity: every node keeps its authored scale and size.
    }
}
