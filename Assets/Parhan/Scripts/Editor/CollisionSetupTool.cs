using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// 2D collision helpers for the top-down scenes (menu: Tools/Rolling Kitchen/Collision).
/// Check Scene only reports. Make Selected Solid and Split Interaction Zone change the
/// selected objects and support Undo.
/// </summary>
public static class CollisionSetupTool
{
    public const string PlayerLayer = "Player";
    public const string ObstacleLayer = "Obstacle";
    public const string InteractionLayer = "Interaction";

    private const string Menu = "Tools/Rolling Kitchen/Collision/";

    // ---------- Check ----------

    [MenuItem(Menu + "Check Scene")]
    private static void CheckMenu()
    {
        var problems = Check();
        foreach (var (message, context) in problems) Debug.LogWarning("[Collision] " + message, context);
        if (problems.Count == 0) Debug.Log("[Collision] OK: no problems found in the active scene.");
        else Debug.LogWarning($"[Collision] {problems.Count} problem(s). Click a message to select the object.");
    }

    public static List<(string message, Object context)> Check()
    {
        var problems = new List<(string, Object)>();
        void Add(string m, Object c) => problems.Add((m, c));

        foreach (string layer in new[] { PlayerLayer, ObstacleLayer, InteractionLayer })
            if (LayerMask.NameToLayer(layer) < 0) Add($"Layer '{layer}' does not exist.", null);

        CheckMatrix(PlayerLayer, ObstacleLayer, Add);
        CheckMatrix(PlayerLayer, InteractionLayer, Add);

        Scene scene = SceneManager.GetActiveScene();
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();

        var players = all.Where(t => t.CompareTag("Player")).ToList();
        if (players.Count == 0) Add("No GameObject is tagged 'Player'.", null);
        foreach (var p in players) CheckPlayer(p.gameObject, Add);

        int obstacle = LayerMask.NameToLayer(ObstacleLayer);
        foreach (var t in all)
        {
            var go = t.gameObject;
            bool isTilemap = go.GetComponent<Tilemap>() != null;
            if (isTilemap) CheckTilemap(go, go.layer == obstacle, Add);
            else if (obstacle >= 0 && go.layer == obstacle) CheckObstacle(go, Add);

            if (IsInteraction(go)) CheckInteraction(go, Add);
        }
        return problems;
    }

    private static void CheckMatrix(string a, string b, System.Action<string, Object> add)
    {
        int la = LayerMask.NameToLayer(a), lb = LayerMask.NameToLayer(b);
        if (la >= 0 && lb >= 0 && Physics2D.GetIgnoreLayerCollision(la, lb))
            add($"Layer Collision Matrix: '{a}' and '{b}' are unticked, so they ignore each other.", null);
    }

    private static void CheckPlayer(GameObject go, System.Action<string, Object> add)
    {
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb == null) { add($"{go.name}: Player has no Rigidbody2D.", go); return; }
        if (rb.bodyType != RigidbodyType2D.Dynamic) add($"{go.name}: Rigidbody2D must be Dynamic.", go);
        if (!rb.simulated) add($"{go.name}: Rigidbody2D 'Simulated' is off.", go);
        if (!Mathf.Approximately(rb.gravityScale, 0f)) add($"{go.name}: Gravity Scale should be 0.", go);
        if ((rb.constraints & RigidbodyConstraints2D.FreezeRotation) == 0) add($"{go.name}: tick Freeze Rotation Z.", go);
        if (!go.GetComponentsInChildren<Collider2D>().Any(c => c.enabled && !c.isTrigger))
            add($"{go.name}: Player has no solid (non-trigger) Collider2D.", go);
        if (go.layer != LayerMask.NameToLayer(PlayerLayer)) add($"{go.name}: should be on layer '{PlayerLayer}'.", go);
    }

    private static void CheckObstacle(GameObject go, System.Action<string, Object> add)
    {
        if (!go.GetComponents<Collider2D>().Any(c => c.enabled && !c.isTrigger))
            add($"{go.name}: obstacle has no solid (non-trigger) Collider2D.", go);
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb != null && rb.bodyType != RigidbodyType2D.Static)
            add($"{go.name}: obstacle Rigidbody2D should be Static (it is {rb.bodyType}).", go);
    }

    private static void CheckTilemap(GameObject go, bool isObstacle, System.Action<string, Object> add)
    {
        var tc = go.GetComponent<TilemapCollider2D>();
        if (!isObstacle)
        {
            if (tc != null && tc.enabled && !tc.isTrigger)
                add($"{go.name}: tilemap is solid but not on layer '{ObstacleLayer}'. Ground tiles must not have a collider.", go);
            return;
        }
        if (tc == null) { add($"{go.name}: obstacle tilemap has no Tilemap Collider 2D.", go); return; }
        if (tc.isTrigger) add($"{go.name}: Tilemap Collider 2D must not be a trigger.", go);
        var composite = go.GetComponent<CompositeCollider2D>();
        if (composite == null) add($"{go.name}: add a Composite Collider 2D.", go);
        else if (composite.isTrigger) add($"{go.name}: Composite Collider 2D must not be a trigger.", go);
        if (tc.compositeOperation == Collider2D.CompositeOperation.None)
            add($"{go.name}: set Tilemap Collider 2D > Composite Operation to Merge.", go);
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb != null && rb.bodyType != RigidbodyType2D.Static) add($"{go.name}: Rigidbody2D should be Static.", go);
    }

    private static bool IsInteraction(GameObject go)
    {
        return go.GetComponent<PlayerInteractZone2D>() != null || go.GetComponent<BuildingInteract>() != null;
    }

    private static void CheckInteraction(GameObject go, System.Action<string, Object> add)
    {
        var cols = go.GetComponents<Collider2D>();
        if (!cols.Any(c => c.enabled && c.isTrigger)) add($"{go.name}: interaction zone needs a trigger Collider2D.", go);
        if (cols.Any(c => c.enabled && !c.isTrigger)) add($"{go.name}: solid collider on the interaction object. Keep the zone on a child.", go);
        if (go.GetComponent<SpriteRenderer>() != null)
            add($"{go.name}: interaction script is on the visible prop. Use 'Split Interaction Zone To Child'.", go);
        if (go.layer != LayerMask.NameToLayer(InteractionLayer)) add($"{go.name}: should be on layer '{InteractionLayer}'.", go);
    }

    // ---------- Setup ----------

    [MenuItem(Menu + "Make Selected Solid")]
    private static void MakeSelectedSolid()
    {
        foreach (var go in Selection.gameObjects) MakeSolid(go);
    }

    [MenuItem(Menu + "Split Interaction Zone To Child")]
    private static void SplitSelected()
    {
        foreach (var go in Selection.gameObjects) SplitInteractionZone(go, 1.2f);
    }

    [MenuItem(Menu + "Make Selected Solid", true)]
    [MenuItem(Menu + "Split Interaction Zone To Child", true)]
    private static bool HasSelection() => Selection.gameObjects.Length > 0;

    /// <summary>
    /// Puts a prop/building/tilemap on the Obstacle layer with solid collision. Keeps an existing
    /// solid collider. Split the interaction zone first if the prop has one.
    /// </summary>
    public static void MakeSolid(GameObject go)
    {
        if (go.CompareTag("Player"))
        {
            Debug.LogWarning("[Collision] The Player is not an obstacle.", go);
            return;
        }
        if (IsInteraction(go))
        {
            Debug.LogWarning($"[Collision] {go.name}: run 'Split Interaction Zone To Child' first.", go);
            return;
        }

        Undo.RecordObject(go, "Make Solid");
        int layer = LayerMask.NameToLayer(ObstacleLayer);
        if (layer >= 0) go.layer = layer;

        if (go.GetComponent<Tilemap>() != null)
        {
            var tc = GetOrAdd<TilemapCollider2D>(go);
            GetOrAdd<CompositeCollider2D>(go).geometryType = CompositeCollider2D.GeometryType.Polygons; // also adds a Rigidbody2D
            tc.isTrigger = false;
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        }
        else
        {
            if (!go.GetComponents<Collider2D>().Any(c => c.enabled && !c.isTrigger))
                Undo.AddComponent<PolygonCollider2D>(go); // shaped from the sprite
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Undo.RecordObject(rb, "Make Solid");
                rb.bodyType = RigidbodyType2D.Static;
            }
        }
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    /// <summary>
    /// Moves the interaction script(s) of a prop to a child "InteractZone" whose trigger is the
    /// prop's sprite area grown by <paramref name="padding"/> world units, and removes the old
    /// trigger. References to the moved script from other objects must be re-assigned.
    /// </summary>
    public static GameObject SplitInteractionZone(GameObject prop, float padding)
    {
        var scripts = prop.GetComponents<MonoBehaviour>()
            .Where(m => m is PlayerInteractZone2D || m is BuildingInteract).ToList();
        var renderer = prop.GetComponent<SpriteRenderer>();
        if (scripts.Count == 0 || renderer == null || renderer.sprite == null)
        {
            Debug.LogWarning($"[Collision] {prop.name}: needs a sprite and an interaction script on the same object.", prop);
            return null;
        }

        var zone = new GameObject("InteractZone");
        Undo.RegisterCreatedObjectUndo(zone, "Split Interaction Zone");
        zone.transform.SetParent(prop.transform, false);
        int layer = LayerMask.NameToLayer(InteractionLayer);
        if (layer >= 0) zone.layer = layer;

        var box = zone.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        SetWorldBounds(box, renderer.bounds.center, (Vector2)renderer.bounds.size + Vector2.one * padding * 2f);

        foreach (var s in scripts)
        {
            ComponentUtility.CopyComponent(s);
            ComponentUtility.PasteComponentAsNew(zone);
            Undo.DestroyObjectImmediate(s);
        }
        foreach (var c in prop.GetComponents<Collider2D>())
            if (c.isTrigger) Undo.DestroyObjectImmediate(c);

        EditorSceneManager.MarkSceneDirty(prop.scene);
        return zone;
    }

    /// <summary>Sizes a box in world units (unrotated objects).</summary>
    public static void SetWorldBounds(BoxCollider2D box, Vector2 center, Vector2 size)
    {
        Vector3 scale = box.transform.lossyScale;
        box.offset = box.transform.InverseTransformPoint(center);
        box.size = new Vector2(size.x / Mathf.Abs(scale.x), size.y / Mathf.Abs(scale.y));
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }
}
