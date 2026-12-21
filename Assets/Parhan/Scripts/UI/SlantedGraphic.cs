using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Flat, sharp-edged parallelogram for Persona-style UI panels, tags and buttons.
/// Draws inside its RectTransform: the top edge is shifted right by <see cref="Slant"/> pixels
/// relative to the bottom edge (negative values lean the other way).
/// Combine with a UI <c>Shadow</c> component for hard geometric drop shadows.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
[AddComponentMenu("UI/Rolling Kitchen/Slanted Graphic")]
public class SlantedGraphic : MaskableGraphic
{
    [SerializeField] private float slant = 24f;

    public float Slant
    {
        get => slant;
        set { slant = value; SetVerticesDirty(); }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float s = Mathf.Clamp(slant, -r.width * 0.45f, r.width * 0.45f);
        Color32 c = color;

        // Bottom edge spans [xMin, xMax - s], top edge spans [xMin + s, xMax] (for s >= 0).
        float bl = s >= 0 ? r.xMin : r.xMin - s;
        float br = s >= 0 ? r.xMax - s : r.xMax;
        float tl = s >= 0 ? r.xMin + s : r.xMin;
        float tr = s >= 0 ? r.xMax : r.xMax + s;

        vh.AddVert(new Vector3(bl, r.yMin), c, new Vector2(0, 0));
        vh.AddVert(new Vector3(tl, r.yMax), c, new Vector2(0, 1));
        vh.AddVert(new Vector3(tr, r.yMax), c, new Vector2(1, 1));
        vh.AddVert(new Vector3(br, r.yMin), c, new Vector2(1, 0));
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif
}
