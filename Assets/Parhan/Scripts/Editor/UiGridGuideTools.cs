using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menus for the UI Canvas grid (UiGridGuideOverlay) and Scene View grid presets.
/// Hotkeys can be changed in Edit > Shortcuts.
/// </summary>
public static class UiGridGuideTools
{
    private const string UiMenu = "Tools/Rolling Kitchen/UI Grid/";
    private const string SceneMenu = "Tools/Rolling Kitchen/Scene Grid/";

    // ---------- UI grid ----------

    [MenuItem(UiMenu + "Toggle &#g", false, 0)] // Alt+Shift+G
    private static void Toggle()
    {
        if (Find() == null && !EditorApplication.isPlaying)
        {
            UiGridGuideOverlay.Visible = true;
            Add();
            return;
        }
        UiGridGuideOverlay.Visible = !UiGridGuideOverlay.Visible;
    }

    [MenuItem(UiMenu + "Toggle &#g", true)]
    private static bool ToggleValidate()
    {
        UnityEditor.Menu.SetChecked(UiMenu + "Toggle", UiGridGuideOverlay.Visible && Find() != null);
        return true;
    }

    [MenuItem(UiMenu + "Add To Canvas", false, 1)]
    private static void Add()
    {
        var existing = Find();
        if (existing != null)
        {
            Selection.activeObject = existing.gameObject;
            return;
        }

        Canvas canvas = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = Object.FindObjectsByType<Canvas>().FirstOrDefault(c => c.isRootCanvas);
        if (canvas == null)
        {
            Debug.LogWarning("[UI Grid] No Canvas in the open scene.");
            return;
        }
        AddTo(canvas.rootCanvas);
    }

    public static UiGridGuideOverlay AddTo(Canvas canvas)
    {
        var go = new GameObject("UiGridGuide (Editor Only)", typeof(RectTransform)) { layer = canvas.gameObject.layer };
        Undo.RegisterCreatedObjectUndo(go, "Add UI Grid");
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.SetAsLastSibling();
        go.tag = "EditorOnly";
        var overlay = go.AddComponent<UiGridGuideOverlay>();
        SceneVisibilityManager.instance.DisablePicking(go, false); // clicks in the Scene view go to the UI below
        EditorSceneManager.MarkSceneDirty(go.scene);
        return overlay;
    }

    [MenuItem(UiMenu + "Snap Selected To Grid (top-left corner)", false, 20)]
    private static void SnapSelected()
    {
        var grid = Find();
        foreach (var rt in Selection.transforms.OfType<RectTransform>()) Snap(rt, grid);
    }

    [MenuItem(UiMenu + "Snap Selected To Grid (top-left corner)", true)]
    private static bool SnapValidate() => Find() != null && Selection.transforms.Any(t => t is RectTransform);

    /// <summary>Moves a UI element so its top-left corner sits on the nearest grid crossing.</summary>
    public static void Snap(RectTransform rt, UiGridGuideOverlay grid)
    {
        if (rt == null || grid == null || rt.GetComponent<Canvas>() != null || rt == grid.rectTransform) return;
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners); // 1 = top-left
        Transform space = grid.transform;
        Vector2 local = space.InverseTransformPoint(corners[1]);
        Vector2 origin = grid.LocalOrigin, cell = grid.CellSize;
        var target = new Vector2(
            origin.x + Mathf.Round((local.x - origin.x) / cell.x) * cell.x,
            origin.y + Mathf.Round((local.y - origin.y) / cell.y) * cell.y);

        Undo.RecordObject(rt, "Snap To UI Grid");
        rt.position += space.TransformVector(target - local);
        EditorUtility.SetDirty(rt);
        EditorSceneManager.MarkSceneDirty(rt.gameObject.scene);
    }

    private static UiGridGuideOverlay Find()
    {
        return Object.FindObjectsByType<UiGridGuideOverlay>(FindObjectsInactive.Include).FirstOrDefault();
    }

    // ---------- Scene View grid ----------

    [MenuItem(SceneMenu + "16 px tile (1 unit)", false, 40)]
    private static void Tile16() => SetSceneGrid(1f);

    [MenuItem(SceneMenu + "Half tile, 8 px (0.5 unit)", false, 41)]
    private static void Half() => SetSceneGrid(0.5f);

    [MenuItem(SceneMenu + "Tile pixel, 1 px at PPU 16 (0.0625 unit)", false, 42)]
    private static void Pixel16() => SetSceneGrid(0.0625f);

    [MenuItem(SceneMenu + "Prop pixel, PPU 100 x scale 10 (0.1 unit)", false, 43)]
    private static void PropPixel() => SetSceneGrid(0.1f);

    [MenuItem(SceneMenu + "Kitchen pixel, PPU 100 x scale 9 (0.09 unit)", false, 44)]
    private static void KitchenPixel() => SetSceneGrid(0.09f);

    [MenuItem(SceneMenu + "Show or Hide", false, 60)]
    private static void ToggleSceneGrid()
    {
        var view = SceneView.lastActiveSceneView;
        if (view == null) return;
        view.showGrid = !view.showGrid;
        view.Repaint();
    }

    /// <summary>Sets grid size and move increment, shows the grid and turns on grid snapping.</summary>
    public static void SetSceneGrid(float size)
    {
        EditorSnapSettings.gridSize = Vector3.one * size;
        EditorSnapSettings.move = Vector3.one * size;
        EditorSnapSettings.gridSnapEnabled = true; // Unity only applies it with the handle in Global mode
        Tools.pivotRotation = PivotRotation.Global;
        var view = SceneView.lastActiveSceneView;
        if (view == null) return;
        view.in2DMode = true;
        view.showGrid = true;
        view.Repaint();
    }
}

[CustomEditor(typeof(UiGridGuideOverlay))]
public class UiGridGuideOverlayEditor : Editor
{
    public override void OnInspectorGUI()
    {
        bool visible = UiGridGuideOverlay.Visible;
        if (GUILayout.Button(visible ? "Hide Grid  (Alt+Shift+G)" : "Show Grid  (Alt+Shift+G)", GUILayout.Height(28)))
            UiGridGuideOverlay.Visible = !visible;

        EditorGUILayout.BeginHorizontal();
        foreach (int size in new[] { 8, 20, 40, 60, 120 })
            if (GUILayout.Button(size.ToString())) SetCell(size);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox("These sizes divide 1920x1080 exactly. Hidden in Play mode and removed from builds.", MessageType.None);

        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "m_Material", "m_Color", "m_RaycastTarget", "m_RaycastPadding", "m_Maskable", "m_OnCullStateChanged");
        serializedObject.ApplyModifiedProperties();
    }

    private void SetCell(int size)
    {
        serializedObject.Update();
        serializedObject.FindProperty("cellSize").vector2Value = new Vector2(size, size);
        serializedObject.ApplyModifiedProperties();
    }
}
