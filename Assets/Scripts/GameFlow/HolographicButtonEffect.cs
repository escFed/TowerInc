using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.UI.Button))]
public sealed class HolographicButtonEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [SerializeField] private Color accent = new Color(0.21f, 0.78f, 0.96f);
    [SerializeField, Min(0.01f)] private float hoverDuration = 0.14f;
    [SerializeField, Min(0.01f)] private float scanDuration = 0.42f;
    [SerializeField, Min(0.01f)] private float clickDuration = 0.4f;
    [SerializeField, Range(0.95f, 1f)] private float pressedScale = 0.99f;

    private UnityEngine.UI.Button button;
    private RectTransform rect;
    private HolographicButtonGraphic graphic;
    private Vector3 restingScale;
    private bool hovered;
    private bool selected;
    private bool pressed;
    private bool activationAllowed = true;
    private float hover;
    private float compression = 1f;
    private float scanTime = -1f;
    private float rippleTime = -1f;
    private Vector2 rippleOrigin = new Vector2(0.5f, 0.5f);

    private bool Available => button != null && button.IsActive() && button.IsInteractable() && activationAllowed;

    private void Awake()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        rect = (RectTransform)transform;
        restingScale = rect.localScale;
        GameObject overlay = new GameObject("HolographicFeedback", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(HolographicButtonGraphic));
        overlay.layer = gameObject.layer;
        RectTransform overlayRect = (RectTransform)overlay.transform;
        overlayRect.SetParent(rect, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
        graphic = overlay.GetComponent<HolographicButtonGraphic>();
        graphic.raycastTarget = false;
        graphic.color = Color.white;
    }

    private void OnEnable()
    {
        ResetFeedback();
        if (graphic != null) graphic.enabled = true;
        RefreshGraphic();
    }

    private void OnDisable()
    {
        ResetFeedback();
        if (graphic != null) graphic.enabled = false;
    }

    private void OnDestroy()
    {
        if (graphic != null) Destroy(graphic.gameObject);
    }

    public void SetAvailability(Color color, bool canActivate)
    {
        accent = color;
        activationAllowed = canActivate;
        if (!Available) CancelActivation();
        RefreshGraphic();
    }

    private void Update()
    {
        bool available = Available;
        if (!available) CancelActivation();
        float delta = Time.unscaledDeltaTime;
        hover = Mathf.MoveTowards(hover, available && (hovered || selected) ? 1f : 0f,
            delta / Mathf.Max(0.01f, hoverDuration));
        if (scanTime >= 0f)
        {
            scanTime += delta;
            if (scanTime >= scanDuration || !available) scanTime = -1f;
        }
        if (rippleTime >= 0f)
        {
            rippleTime += delta;
            if (rippleTime >= clickDuration) rippleTime = -1f;
        }
        float targetScale = pressed && available ? pressedScale : 1f;
        float next = Mathf.MoveTowards(compression, targetScale, delta * 0.25f);
        if (!Mathf.Approximately(next, compression))
        {
            compression = next;
            rect.localScale = restingScale * compression;
        }
        RefreshGraphic();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (Available) scanTime = 0f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
        scanTime = -1f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!Available || eventData.button != PointerEventData.InputButton.Left) return;
        if (Mathf.Approximately(compression, 1f)) restingScale = rect.localScale;
        pressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        bool activate = pressed && hovered && Available;
        pressed = false;
        if (!activate) return;
        Rect area = rect.rect;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position,
                eventData.pressEventCamera, out Vector2 local))
            rippleOrigin = new Vector2(Mathf.InverseLerp(area.xMin, area.xMax, local.x),
                Mathf.InverseLerp(area.yMin, area.yMax, local.y));
        else
            rippleOrigin = new Vector2(0.5f, 0.5f);
        rippleTime = 0f;
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        if (Available) scanTime = 0f;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        pressed = false;
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (!Available) return;
        rippleOrigin = new Vector2(0.5f, 0.5f);
        rippleTime = 0f;
    }

    private void CancelActivation()
    {
        pressed = false;
        scanTime = rippleTime = -1f;
    }

    private void ResetFeedback()
    {
        hovered = selected = pressed = false;
        hover = 0f;
        scanTime = rippleTime = -1f;
        compression = 1f;
        if (rect != null) rect.localScale = restingScale;
    }

    private void RefreshGraphic()
    {
        if (graphic == null) return;
        graphic.SetFeedback(accent, Available, hover,
            scanTime < 0f ? -1f : scanTime / Mathf.Max(0.01f, scanDuration),
            rippleTime < 0f ? -1f : rippleTime / Mathf.Max(0.01f, clickDuration), rippleOrigin);
    }
}
