using UnityEngine;

/// <summary>
/// Smooth 2D follow camera whose whole view stays inside a PlayArea2D. The half-height and
/// half-width of the view are taken into account, and the view shrinks if it would be larger
/// than the area (for example on an ultrawide screen). Runs in LateUpdate; set the Player's
/// Rigidbody2D to Interpolate so its motion is smooth between physics steps.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]
public class BoundedCityCamera2D : MonoBehaviour
{
    public enum PixelSnap
    {
        None,
        /// <summary>Whole screen pixels: no shimmer, smallest steps.</summary>
        ScreenPixel,
        /// <summary>Whole art pixels: steadier, but the camera moves in visible steps.</summary>
        ArtPixel
    }

    [Header("Target")]
    [Tooltip("Empty = the object with the Player tag.")]
    [SerializeField] private Transform target;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Vector2 offset;

    [Header("Bounds")]
    [SerializeField] private PlayArea2D bounds;

    [Header("Motion")]
    [Tooltip("Seconds to catch up. 0 = locked to the Player.")]
    [SerializeField, Min(0f)] private float smoothTime = 0.12f;
    [SerializeField] private float cameraZ = -10f;

    [Header("Pixel stability")]
    [SerializeField] private PixelSnap pixelSnap = PixelSnap.ScreenPixel;
    [Tooltip("World size of one art pixel (PPU 100 at scale 10 = 0.1).")]
    [SerializeField, Min(0.001f)] private float artPixelSize = 0.1f;

    private Camera cam;
    private Vector2 position;   // unsnapped, so snapping never feeds back into the smoothing
    private Vector2 velocity;
    private float fullSize;
    private bool placed;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        fullSize = cam.orthographicSize;
    }

    private void OnEnable() => placed = false;

    /// <summary>Jumps to the target on the next frame, without smoothing (after a teleport).</summary>
    public void SnapToTarget() => placed = false;

    private void LateUpdate()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag(playerTag);
            if (player == null) return;
            target = player.transform;
            placed = false;
        }

        FitView();
        Vector2 goal = Clamp((Vector2)target.position + offset);
        if (!placed) // first LateUpdate: spawn points have already moved the Player in Start
        {
            placed = true;
            position = goal;
            velocity = Vector2.zero;
        }
        else if (smoothTime <= 0f)
        {
            position = goal;
        }
        else if (Time.deltaTime > 0f) // paused: stay put
        {
            position = Clamp(Vector2.SmoothDamp(position, goal, ref velocity, smoothTime));
        }

        Vector2 shown = Clamp(Snap(position)); // clamp again: rounding must not step past the edge
        transform.position = new Vector3(shown.x, shown.y, cameraZ);
    }

    private void FitView()
    {
        if (bounds == null) return;
        Rect a = bounds.Area;
        cam.orthographicSize = Mathf.Min(fullSize, a.height * 0.5f, a.width * 0.5f / cam.aspect);
    }

    private Vector2 Clamp(Vector2 p)
    {
        if (bounds == null) return p;
        Rect a = bounds.Area;
        float halfHeight = cam.orthographicSize, halfWidth = halfHeight * cam.aspect;
        return new Vector2(
            ClampAxis(p.x, a.xMin + halfWidth, a.xMax - halfWidth),
            ClampAxis(p.y, a.yMin + halfHeight, a.yMax - halfHeight));
    }

    private static float ClampAxis(float value, float min, float max)
    {
        return min > max ? (min + max) * 0.5f : Mathf.Clamp(value, min, max);
    }

    private Vector2 Snap(Vector2 p)
    {
        float step = pixelSnap == PixelSnap.None ? 0f
            : pixelSnap == PixelSnap.ArtPixel ? artPixelSize
            : 2f * cam.orthographicSize / Mathf.Max(1, cam.pixelHeight);
        if (step <= 0f) return p;
        return new Vector2(Mathf.Round(p.x / step) * step, Mathf.Round(p.y / step) * step);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (bounds == null) Debug.LogWarning($"{name}: assign a PlayArea2D to Bounds, otherwise the camera is not limited.", this);
        if (TryGetComponent(out Rigidbody2D _))
            Debug.LogWarning($"{name}: remove the Rigidbody2D from the camera; it fights the follow script.", this);
    }
#endif
}
