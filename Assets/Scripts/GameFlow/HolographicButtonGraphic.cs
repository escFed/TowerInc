using UnityEngine;
using UnityEngine.UI;

// A single non-interactive mesh keeps the authored button, labels and raycasts intact.
public sealed class HolographicButtonGraphic : MaskableGraphic
{
    private Color accent;
    private bool available;
    private float hover;
    private float scan = -1f;
    private float ripple = -1f;
    private Vector2 origin;

    public void SetFeedback(Color color, bool enabledState, float highlight, float scanProgress,
        float rippleProgress, Vector2 rippleOrigin)
    {
        if (accent == color && available == enabledState && hover == highlight &&
            scan == scanProgress && ripple == rippleProgress && origin == rippleOrigin) return;
        accent = color;
        available = enabledState;
        hover = highlight;
        scan = scanProgress;
        ripple = rippleProgress;
        origin = rippleOrigin;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect bounds = rectTransform.rect;
        if (bounds.width < 8f || bounds.height < 8f) return;
        float opacity = available ? Mathf.Lerp(0.32f, 0.95f, hover) : 0.08f;
        float inset = Mathf.Lerp(2f, 6f, hover);
        Rect frame = Rect.MinMaxRect(bounds.xMin + inset, bounds.yMin + inset,
            bounds.xMax - inset, bounds.yMax - inset);
        float length = Mathf.Min(20f, Mathf.Min(bounds.width, bounds.height) * 0.2f);
        Corner(mesh, bounds, frame.xMin, frame.yMin, length, 1f, 1f, opacity);
        Corner(mesh, bounds, frame.xMax, frame.yMin, length, -1f, 1f, opacity);
        Corner(mesh, bounds, frame.xMin, frame.yMax, length, 1f, -1f, opacity);
        Corner(mesh, bounds, frame.xMax, frame.yMax, length, -1f, -1f, opacity);
        if (!available) return;

        Quad(mesh, bounds, bounds, 0.012f + hover * 0.025f);
        if (hover > 0f)
            for (float y = bounds.yMin + 4f; y < bounds.yMax; y += 8f)
                Quad(mesh, new Rect(bounds.xMin, y, bounds.width, 1f), bounds, hover * 0.025f);

        if (scan >= 0f)
        {
            float y = Mathf.Lerp(bounds.yMax + 10f, bounds.yMin - 10f, scan);
            Quad(mesh, new Rect(bounds.xMin, y - 9f, bounds.width, 18f), bounds, 0.045f);
            Quad(mesh, new Rect(bounds.xMin, y - 2f, bounds.width, 4f), bounds, 0.16f);
        }
        if (ripple >= 0f)
        {
            Vector2 center = new Vector2(Mathf.Lerp(bounds.xMin, bounds.xMax, origin.x),
                Mathf.Lerp(bounds.yMin, bounds.yMax, origin.y));
            float radius = Mathf.Lerp(3f, bounds.size.magnitude, ripple);
            float alpha = (1f - ripple) * 0.45f;
            Vector2 previous = center + Vector2.right * radius;
            for (int index = 1; index <= 48; index++)
            {
                float angle = index * (Mathf.PI * 2f / 48f);
                Vector2 next = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                Line(mesh, previous, next, bounds, alpha);
                previous = next;
            }
        }
    }

    private void Corner(VertexHelper mesh, Rect bounds, float x, float y, float length,
        float horizontal, float vertical, float alpha)
    {
        float left = horizontal > 0f ? x : x - length;
        float bottom = vertical > 0f ? y : y - length;
        Quad(mesh, new Rect(left - 1f, y - 2f, length + 2f, 4f), bounds, alpha * 0.16f);
        Quad(mesh, new Rect(x - 2f, bottom - 1f, 4f, length + 2f), bounds, alpha * 0.16f);
        Quad(mesh, new Rect(left, y - 0.9f, length, 1.8f), bounds, alpha);
        Quad(mesh, new Rect(x - 0.9f, bottom, 1.8f, length), bounds, alpha);
    }

    private void Quad(VertexHelper mesh, Rect rect, Rect bounds, float alpha)
    {
        float left = Mathf.Max(rect.xMin, bounds.xMin);
        float right = Mathf.Min(rect.xMax, bounds.xMax);
        float bottom = Mathf.Max(rect.yMin, bounds.yMin);
        float top = Mathf.Min(rect.yMax, bounds.yMax);
        if (left >= right || bottom >= top) return;
        int start = mesh.currentVertCount;
        Color32 tint = new Color(accent.r, accent.g, accent.b, alpha * color.a);
        mesh.AddVert(new Vector3(left, bottom), tint, Vector2.zero);
        mesh.AddVert(new Vector3(left, top), tint, Vector2.zero);
        mesh.AddVert(new Vector3(right, top), tint, Vector2.zero);
        mesh.AddVert(new Vector3(right, bottom), tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }

    private void Line(VertexHelper mesh, Vector2 from, Vector2 to, Rect bounds, float alpha)
    {
        Vector2 delta = to - from;
        float first = 0f;
        float last = 1f;
        if (!Clip(-delta.x, from.x - bounds.xMin, ref first, ref last) ||
            !Clip(delta.x, bounds.xMax - from.x, ref first, ref last) ||
            !Clip(-delta.y, from.y - bounds.yMin, ref first, ref last) ||
            !Clip(delta.y, bounds.yMax - from.y, ref first, ref last)) return;
        Vector2 a = from + delta * first;
        Vector2 b = from + delta * last;
        Vector2 normal = new Vector2(-delta.y, delta.x).normalized * 0.85f;
        int start = mesh.currentVertCount;
        Color32 tint = new Color(accent.r, accent.g, accent.b, alpha * color.a);
        AddLineVertex(mesh, a - normal, bounds, tint);
        AddLineVertex(mesh, a + normal, bounds, tint);
        AddLineVertex(mesh, b + normal, bounds, tint);
        AddLineVertex(mesh, b - normal, bounds, tint);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }

    private static void AddLineVertex(VertexHelper mesh, Vector2 point, Rect bounds, Color32 tint)
    {
        mesh.AddVert(new Vector3(Mathf.Clamp(point.x, bounds.xMin, bounds.xMax),
            Mathf.Clamp(point.y, bounds.yMin, bounds.yMax)), tint, Vector2.zero);
    }

    private static bool Clip(float direction, float distance, ref float first, ref float last)
    {
        if (Mathf.Approximately(direction, 0f)) return distance >= 0f;
        float ratio = distance / direction;
        if (direction < 0f)
        {
            if (ratio > last) return false;
            first = Mathf.Max(first, ratio);
        }
        else
        {
            if (ratio < first) return false;
            last = Mathf.Min(last, ratio);
        }
        return true;
    }
}
