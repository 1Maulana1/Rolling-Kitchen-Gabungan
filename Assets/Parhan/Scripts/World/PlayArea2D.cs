using UnityEngine;

/// <summary>
/// A rectangle in world space, resized with handles in the Scene view (select the object).
/// Used by BoundedCityCamera2D (what may be shown) and PlayerBoundary2D (where the Player may walk).
/// It has no collider of its own, so it never affects physics or triggers.
/// </summary>
public class PlayArea2D : MonoBehaviour
{
    [Tooltip("World-space rectangle. The object's own position, rotation and scale are ignored.")]
    [SerializeField] private Rect area = new Rect(-10f, -10f, 20f, 20f);
    [SerializeField] private Color gizmoColor = new Color(0.2f, 0.9f, 1f);

    public Rect Area
    {
        get => area;
        set => area = value;
    }

#if UNITY_EDITOR
    public Color GizmoColor => gizmoColor;

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(area.center, area.size);
    }

    private void OnValidate()
    {
        area.width = Mathf.Max(1f, area.width);
        area.height = Mathf.Max(1f, area.height);
    }
#endif
}
