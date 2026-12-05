using UnityEngine;

// Persistent artwork stays assigned while the Image temporarily shows a mystery lock.
public sealed class ShopNodeArt : MonoBehaviour, ICanvasRaycastFilter
{
    [SerializeField] private Sprite towerIcon;
    public Sprite TowerIcon => towerIcon;

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        RectTransform rect = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out Vector2 point)) return false;
        point -= rect.rect.center;
        float x = Mathf.Abs(point.x) / Mathf.Max(0.001f, rect.rect.width * 0.5f);
        float y = Mathf.Abs(point.y) / Mathf.Max(0.001f, rect.rect.height * 0.5f);
        return x <= 1 && y <= 1 && x + y <= Mathf.Sqrt(2);
    }
}
