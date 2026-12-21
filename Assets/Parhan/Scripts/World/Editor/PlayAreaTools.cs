using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Scene-view resize handles for PlayArea2D.</summary>
[CustomEditor(typeof(PlayArea2D))]
public class PlayArea2DEditor : Editor
{
    private readonly BoxBoundsHandle handle = new BoxBoundsHandle { axes = PrimitiveBoundsHandle.Axes.X | PrimitiveBoundsHandle.Axes.Y };

    private void OnSceneGUI()
    {
        var play = (PlayArea2D)target;
        Rect a = play.Area;
        handle.center = a.center;
        handle.size = a.size;
        handle.SetColor(play.GizmoColor);
        EditorGUI.BeginChangeCheck();
        handle.DrawHandle();
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(play, "Resize Play Area");
        // Tiles are 1 unit, so whole units follow the tile edges exactly.
        Vector2 min = Round(handle.center - handle.size * 0.5f), max = Round(handle.center + handle.size * 0.5f);
        play.Area = Rect.MinMaxRect(min.x, min.y, Mathf.Max(min.x + 1f, max.x), Mathf.Max(min.y + 1f, max.y));
        EditorUtility.SetDirty(play);
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var play = (PlayArea2D)target;
        EditorGUILayout.HelpBox("Drag the dots in the Scene view (snaps to whole tiles).", MessageType.None);
        if (GUILayout.Button("Check For Empty Spots")) PlayAreaTools.Report(play);
    }

    private static Vector2 Round(Vector2 v) => new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));
}

public static class PlayAreaTools
{
    private const string Menu = "Tools/Rolling Kitchen/Camera/";

    [MenuItem(Menu + "Check For Empty Spots")]
    private static void CheckMenu()
    {
        var cam = Object.FindAnyObjectByType<BoundedCityCamera2D>(FindObjectsInactive.Include);
        var play = cam != null ? new SerializedObject(cam).FindProperty("bounds").objectReferenceValue as PlayArea2D : null;
        if (play == null) Debug.LogWarning("[Camera] No BoundedCityCamera2D with Bounds in the open scene.");
        else Report(play);
    }

    public static void Report(PlayArea2D play)
    {
        var empty = EmptyTiles(play.Area);
        if (empty.Count == 0) Debug.Log($"[Camera] OK: every tile in {play.name} {play.Area} is painted.", play);
        else Debug.LogWarning($"[Camera] {empty.Count} unpainted tile(s) inside {play.name}, first at {empty[0]}. Shrink the area or paint them.", play);
    }

    /// <summary>1x1 cells inside the area that no tilemap covers.</summary>
    public static List<Vector2Int> EmptyTiles(Rect area)
    {
        var maps = Object.FindObjectsByType<Tilemap>().Where(t => t.GetComponent<TilemapRenderer>() != null).ToList();
        var empty = new List<Vector2Int>();
        for (int y = Mathf.FloorToInt(area.yMin); y < Mathf.CeilToInt(area.yMax); y++)
        for (int x = Mathf.FloorToInt(area.xMin); x < Mathf.CeilToInt(area.xMax); x++)
        {
            var center = new Vector3(x + 0.5f, y + 0.5f, 0f);
            if (!maps.Any(m => m.HasTile(m.WorldToCell(center)))) empty.Add(new Vector2Int(x, y));
        }
        return empty;
    }

    [MenuItem(Menu + "Set Up Bounded Camera In Open Scene")]
    private static void SetUpMenu()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[Camera] No Main Camera in the open scene.");
            return;
        }
        float h = cam.orthographicSize * 3f;
        Vector2 c = cam.transform.position;
        var start = new Rect(c.x - h * 1.5f, c.y - h * 0.5f, h * 3f, h);
        SetUp(cam, start, start);
    }

    /// <summary>Adds the follow camera, its bounds and the player walls. Existing areas are kept.</summary>
    public static void SetUp(Camera cam, Rect view, Rect walk)
    {
        if (cam.TryGetComponent(out Rigidbody2D rb)) Undo.DestroyObjectImmediate(rb);
        var follow = cam.GetComponent<BoundedCityCamera2D>();

        PlayArea2D viewArea = Area("CameraBounds", view, new Color(0.2f, 0.9f, 1f));
        PlayArea2D walkArea = Area("PlayerBounds", walk, new Color(1f, 0.6f, 0.2f));
        if (walkArea.GetComponent<PlayerBoundary2D>() == null) Undo.AddComponent<PlayerBoundary2D>(walkArea.gameObject);

        if (follow == null) follow = Undo.AddComponent<BoundedCityCamera2D>(cam.gameObject);
        var player = GameObject.FindGameObjectWithTag("Player");
        var so = new SerializedObject(follow);
        so.FindProperty("bounds").objectReferenceValue = viewArea;
        if (player != null) so.FindProperty("target").objectReferenceValue = player.transform;
        so.ApplyModifiedProperties();

        if (player != null && player.TryGetComponent(out Rigidbody2D body) && body.interpolation != RigidbodyInterpolation2D.Interpolate)
        {
            Undo.RecordObject(body, "Interpolate");
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
    }

    private static PlayArea2D Area(string name, Rect rect, Color color)
    {
        var existing = Object.FindObjectsByType<PlayArea2D>(FindObjectsInactive.Include).FirstOrDefault(p => p.name == name);
        if (existing != null) return existing;
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Add " + name);
        var play = go.AddComponent<PlayArea2D>();
        play.Area = rect;
        var so = new SerializedObject(play);
        so.FindProperty("gizmoColor").colorValue = color;
        so.ApplyModifiedPropertiesWithoutUndo();
        return play;
    }
}
