using UnityEngine;

/// <summary>
/// Depth sorting for a top-down scene: the lower an object's bottom edge is on screen,
/// the later it draws. Put it on the Player (Moves on) and on each prop (Moves off).
/// All sorted objects must share a sorting layer; floors and walls use lower orders.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class YSort2D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer target;
    [Tooltip("Orders per world unit. 10 = one step per art pixel at 0.1 unit per pixel.")]
    [SerializeField] private float precision = 10f;
    [SerializeField] private int baseOrder;
    [Tooltip("Shifts the sort line up (+) or down (-) from the sprite's bottom edge, in world units.")]
    [SerializeField] private float sortOffset;
    [Tooltip("On for things that move (the Player). Off: sorted once when the scene starts.")]
    [SerializeField] private bool moves;

    private void Reset() => target = GetComponent<SpriteRenderer>();

    private void OnEnable() => Apply();

    private void LateUpdate()
    {
        if (moves || !Application.isPlaying) Apply();
    }

    public void Apply()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (target == null) return;
        float y = target.bounds.min.y + sortOffset;
        target.sortingOrder = baseOrder - Mathf.RoundToInt(y * precision);
    }
}
