using System;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// Order bubble shown above one customer: dish icon, "#n DISH NAME", a patience bar
    /// and seconds left. Lives on the screen-space HUD canvas and follows the customer's
    /// world position every frame. Clicking it raises Clicked (used to serve that customer).
    /// </summary>
    public class CustomerSlotUI : MonoBehaviour
    {
        [SerializeField] private Image dishIcon;
        [SerializeField] private Text dishNameText;
        [SerializeField] private Text timerText;
        [SerializeField] private RectTransform timerFill;
        [SerializeField] private Graphic timerFillGraphic;
        [SerializeField] private Button button;

        [Header("Placement")]
        [Tooltip("World offset from the customer anchor to the top of the head.")]
        [SerializeField] private Vector3 headOffset = new Vector3(0f, 2.6f, 0f);
        [Tooltip("Extra screen offset (reference pixels) above the head.")]
        [SerializeField] private Vector2 screenOffset = new Vector2(0f, 16f);

        [Header("Safe zone")]
        [Tooltip("Screen region the bubble must stay inside (e.g. the top band of the customer window). Empty = no clamping.")]
        [SerializeField] private RectTransform safeArea;
        [Tooltip("Keep the bubble at the top of the safe zone (only X follows the customer), so it never drifts toward the stove/QTE.")]
        [SerializeField] private bool pinToSafeAreaTop = true;

        [Header("Warning")]
        [SerializeField, Range(0f, 1f)] private float lowFraction = 0.35f;
        [SerializeField, Range(0f, 1f)] private float criticalFraction = 0.15f;

        public event Action<Customer> Clicked;

        private Customer customer;
        private Transform anchor;
        private Camera worldCamera;
        private RectTransform rect;

        private void Awake()
        {
            rect = (RectTransform)transform;
            if (button != null) button.onClick.AddListener(() => { if (customer != null) Clicked?.Invoke(customer); });
        }

        public void Show(Customer c, Transform follow, Camera cam)
        {
            customer = c;
            anchor = follow;
            worldCamera = cam;
            if (dishIcon != null)
            {
                dishIcon.sprite = SpriteCrop.Tight(c.Dish != null ? c.Dish.Icon : null);
                dishIcon.enabled = dishIcon.sprite != null;
                dishIcon.preserveAspect = true;
            }
            if (dishNameText != null) dishNameText.text = $"#{c.Number}  {(c.Dish != null ? c.Dish.DisplayName.ToUpperInvariant() : "?")}";
            gameObject.SetActive(true);
            transform.localScale = Vector3.one;
            Tick(c, false);
            Follow();
        }

        public void Hide()
        {
            customer = null;
            gameObject.SetActive(false);
        }

        public void Tick(Customer c, bool frozen)
        {
            if (c != customer) return;
            float n = c.Normalized;
            if (timerFill != null)
            {
                timerFill.anchorMax = new Vector2(n, timerFill.anchorMax.y);
                timerFill.offsetMax = new Vector2(0f, timerFill.offsetMax.y);
            }
            Color col = n <= criticalFraction ? RKPalette.Crimson : n <= lowFraction ? RKPalette.Tangerine : RKPalette.Gold;
            if (timerFillGraphic != null) timerFillGraphic.color = col;
            if (timerText != null)
            {
                timerText.text = Mathf.CeilToInt(Mathf.Max(0f, c.Remaining)) + "s";
                timerText.color = n <= criticalFraction ? RKPalette.Crimson : RKPalette.Cream;
            }
            // Gentle pulse when nearly out of time (not while frozen).
            float s = !frozen && n <= criticalFraction ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)) : 1f;
            transform.localScale = Vector3.one * s;
        }

        private void LateUpdate() => Follow();

        private void Follow()
        {
            if (anchor == null || worldCamera == null || rect == null) return;
            var parent = rect.parent as RectTransform;
            var canvas = rect.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 screen = worldCamera.WorldToScreenPoint(anchor.position + headOffset);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out Vector2 local)) return;

            Vector2 pos = local + screenOffset;
            if (safeArea != null)
            {
                Rect area = RectInParent(safeArea, parent);
                Vector2 size = rect.rect.size;
                Vector2 pivot = rect.pivot;
                float minX = area.xMin + size.x * pivot.x, maxX = area.xMax - size.x * (1f - pivot.x);
                float minY = area.yMin + size.y * pivot.y, maxY = area.yMax - size.y * (1f - pivot.y);
                pos.x = minX <= maxX ? Mathf.Clamp(pos.x, minX, maxX) : area.center.x;
                pos.y = pinToSafeAreaTop ? maxY : (minY <= maxY ? Mathf.Clamp(pos.y, minY, maxY) : area.center.y);
            }
            rect.localPosition = pos;
        }

        /// <summary>The area's rectangle expressed in the bubble parent's local space.</summary>
        private static Rect RectInParent(RectTransform area, RectTransform parent)
        {
            var corners = new Vector3[4];
            area.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
