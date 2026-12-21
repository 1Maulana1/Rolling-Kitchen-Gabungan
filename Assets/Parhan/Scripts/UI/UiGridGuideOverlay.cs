using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor-only layout grid for a UI Canvas (like the canvas grid in a drawing app).
/// Visible in the Scene and Game views while editing. Never drawn in Play mode, and tagged
/// EditorOnly so the object is stripped from builds. Never blocks clicks.
/// Add it with Tools/Rolling Kitchen/UI Grid/Add To Canvas.
/// Sizes are canvas units: pixels at the Canvas Scaler's reference resolution.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
[AddComponentMenu("UI/Rolling Kitchen/UI Grid Guide Overlay")]
public class UiGridGuideOverlay : MaskableGraphic
{
    [Header("Grid")]
    [SerializeField] private Vector2 cellSize = new Vector2(40f, 40f);
    [Tooltip("Shifts the grid from the top-left corner (X right, Y down).")]
    [SerializeField] private Vector2 offset;
    [SerializeField, Min(0.5f)] private float lineThickness = 1f;
    [SerializeField] private Color lineColor = new Color(0f, 1f, 1f, 0.25f);

    [Header("Major lines")]
    [Tooltip("Every Nth line is drawn stronger. 0 = none.")]
    [SerializeField, Min(0)] private int majorEvery = 3;
    [SerializeField, Min(0.5f)] private float majorThickness = 2f;
    [SerializeField] private Color majorColor = new Color(0f, 1f, 1f, 0.55f);

    [Header("Guides")]
    [SerializeField] private bool showCenterLines = true;
    [SerializeField] private Color centerColor = new Color(1f, 0f, 0.6f, 0.8f);
    [Tooltip("Frame inset from the screen edge. 0 = none.")]
    [SerializeField, Min(0f)] private float safeMargin = 32f;
    [SerializeField] private Color marginColor = new Color(1f, 0.9f, 0f, 0.8f);

    private const float MinCell = 4f;

    public Vector2 CellSize
    {
        get => new Vector2(Mathf.Max(MinCell, cellSize.x), Mathf.Max(MinCell, cellSize.y));
        set { cellSize = value; SetVerticesDirty(); }
    }

    /// <summary>Grid origin (top-left plus offset) in this RectTransform's local space.</summary>
    public Vector2 LocalOrigin
    {
        get
        {
            Rect r = rectTransform.rect;
            return new Vector2(r.xMin + offset.x, r.yMax - offset.y);
        }
    }

#if UNITY_EDITOR
    private const string VisibleKey = "RollingKitchenParhan.UiGrid.Visible";

    /// <summary>One on/off switch for every grid, stored per computer so toggling never dirties a scene.</summary>
    public static bool Visible
    {
        get => UnityEditor.EditorPrefs.GetBool(VisibleKey, true);
        set
        {
            UnityEditor.EditorPrefs.SetBool(VisibleKey, value);
            foreach (var grid in FindObjectsByType<UiGridGuideOverlay>(FindObjectsInactive.Include)) grid.SetVerticesDirty();
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
            UnityEditor.SceneView.RepaintAll();
        }
    }
#endif

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
#if UNITY_EDITOR
        if (Application.isPlaying || !Visible) return;

        Rect r = rectTransform.rect;
        Vector2 cell = CellSize;
        Vector2 origin = LocalOrigin;

        // Minor lines first so major lines and guides stay on top.
        DrawLines(vh, r, cell, origin, false);
        if (majorEvery > 0) DrawLines(vh, r, cell, origin, true);

        if (safeMargin > 0f)
        {
            float m = safeMargin, t = majorThickness;
            VLine(vh, r, r.xMin + m, t, marginColor, r.yMin + m, r.yMax - m);
            VLine(vh, r, r.xMax - m, t, marginColor, r.yMin + m, r.yMax - m);
            HLine(vh, r, r.yMin + m, t, marginColor, r.xMin + m, r.xMax - m);
            HLine(vh, r, r.yMax - m, t, marginColor, r.xMin + m, r.xMax - m);
        }
        if (showCenterLines)
        {
            VLine(vh, r, r.center.x, majorThickness, centerColor, r.yMin, r.yMax);
            HLine(vh, r, r.center.y, majorThickness, centerColor, r.xMin, r.xMax);
        }
#endif
    }

#if UNITY_EDITOR
    private void DrawLines(VertexHelper vh, Rect r, Vector2 cell, Vector2 origin, bool major)
    {
        Color c = major ? majorColor : lineColor;
        float t = major ? majorThickness : lineThickness;

        int first = Mathf.CeilToInt((r.xMin - origin.x) / cell.x), last = Mathf.FloorToInt((r.xMax - origin.x) / cell.x);
        for (int i = first; i <= last; i++)
            if (IsMajor(i) == major) VLine(vh, r, origin.x + i * cell.x, t, c, r.yMin, r.yMax);

        first = Mathf.CeilToInt((origin.y - r.yMax) / cell.y);
        last = Mathf.FloorToInt((origin.y - r.yMin) / cell.y);
        for (int i = first; i <= last; i++)
            if (IsMajor(i) == major) HLine(vh, r, origin.y - i * cell.y, t, c, r.xMin, r.xMax);
    }

    private bool IsMajor(int index) => majorEvery > 0 && index % majorEvery == 0;

    private static void VLine(VertexHelper vh, Rect r, float x, float t, Color c, float y0, float y1)
    {
        Quad(vh, Mathf.Max(r.xMin, x - t * 0.5f), y0, Mathf.Min(r.xMax, x + t * 0.5f), y1, c);
    }

    private static void HLine(VertexHelper vh, Rect r, float y, float t, Color c, float x0, float x1)
    {
        Quad(vh, x0, Mathf.Max(r.yMin, y - t * 0.5f), x1, Mathf.Min(r.yMax, y + t * 0.5f), c);
    }

    private static void Quad(VertexHelper vh, float x0, float y0, float x1, float y1, Color c)
    {
        int i = vh.currentVertCount;
        Color32 c32 = c;
        vh.AddVert(new Vector3(x0, y0), c32, Vector2.zero);
        vh.AddVert(new Vector3(x0, y1), c32, Vector2.zero);
        vh.AddVert(new Vector3(x1, y1), c32, Vector2.zero);
        vh.AddVert(new Vector3(x1, y0), c32, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i + 2, i + 3, i);
    }

    protected override void Reset()
    {
        base.Reset();
        gameObject.tag = "EditorOnly";
        raycastTarget = false;
    }
#endif
}
