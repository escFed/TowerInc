using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ShopGraphViewport : MonoBehaviour, IScrollHandler
{
    [SerializeField] private UnityEngine.UI.ScrollRect scrollRect;

    public void OnScroll(PointerEventData eventData)
    {
        if (scrollRect == null) return;
        scrollRect.OnScroll(eventData);
    }
}
