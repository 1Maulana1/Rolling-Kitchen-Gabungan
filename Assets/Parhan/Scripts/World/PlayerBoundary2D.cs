using UnityEngine;

/// <summary>
/// Keeps the Player inside a PlayArea2D with four invisible solid walls around it.
/// The walls are created when the scene starts, so they always match the area.
/// </summary>
[RequireComponent(typeof(PlayArea2D))]
public class PlayerBoundary2D : MonoBehaviour
{
    [SerializeField] private string wallLayer = "Obstacle";
    [SerializeField, Min(0.5f)] private float thickness = 3f;

    private void Awake()
    {
        Rect a = GetComponent<PlayArea2D>().Area;
        float t = thickness;
        Wall("Left", new Vector2(a.xMin - t * 0.5f, a.center.y), new Vector2(t, a.height + t * 2f));
        Wall("Right", new Vector2(a.xMax + t * 0.5f, a.center.y), new Vector2(t, a.height + t * 2f));
        Wall("Bottom", new Vector2(a.center.x, a.yMin - t * 0.5f), new Vector2(a.width, t));
        Wall("Top", new Vector2(a.center.x, a.yMax + t * 0.5f), new Vector2(a.width, t));
    }

    private void Wall(string side, Vector2 center, Vector2 size)
    {
        var go = new GameObject("Wall_" + side);
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(center, Quaternion.identity);
        int layer = LayerMask.NameToLayer(wallLayer);
        if (layer >= 0) go.layer = layer;
        go.AddComponent<BoxCollider2D>().size = size;
    }
}
