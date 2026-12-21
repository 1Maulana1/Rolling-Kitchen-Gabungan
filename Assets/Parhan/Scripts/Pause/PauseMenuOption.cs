using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RollingKitchenParhan.Pause
{
    public enum PauseAction { Resume, Recipes, Settings, Calendar, MainMenu, Quit }

    /// <summary>
    /// One line on the pause notepad. The RectTransform is the mouse hit area; the visual is a
    /// full-frame sprite that swaps to its highlight. Focus is decided by PauseMenuController,
    /// so mouse and keyboard always share a single highlight.
    /// </summary>
    public class PauseMenuOption : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerClickHandler
    {
        [SerializeField] private PauseAction action;
        [SerializeField] private Image visual;
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite highlightSprite;

        [Header("Feedback")]
        [SerializeField] private float focusScale = 1.03f;
        [SerializeField] private Vector2 focusOffset = new Vector2(8f, 0f);
        [SerializeField] private float feedbackSpeed = 14f;

        public event Action<PauseMenuOption> PointerFocused;
        public event Action<PauseMenuOption> Clicked;

        public PauseAction Action => action;
        public bool IsFocused { get; private set; }

        private Vector2 restPosition;
        private bool captured;
        private float blend;

        private void Awake() => Capture();

        public void SetFocused(bool focused, bool instant = false)
        {
            Capture();
            IsFocused = focused;
            if (visual != null)
                visual.sprite = focused && highlightSprite != null ? highlightSprite : normalSprite;
            if (instant) Apply(focused ? 1f : 0f);
        }

        private void Update()
        {
            float target = IsFocused ? 1f : 0f;
            if (Mathf.Approximately(blend, target)) return;
            Apply(Mathf.MoveTowards(blend, target, Time.unscaledDeltaTime * feedbackSpeed));
        }

        private void Capture()
        {
            if (captured || visual == null) return;
            captured = true;
            restPosition = visual.rectTransform.anchoredPosition;
        }

        private void Apply(float value)
        {
            blend = value;
            if (visual == null) return;
            visual.rectTransform.anchoredPosition = restPosition + focusOffset * value;
            visual.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, focusScale, value);
        }

        public void OnPointerEnter(PointerEventData eventData) => PointerFocused?.Invoke(this);

        // Moving the mouse takes focus back after the keyboard moved it elsewhere.
        public void OnPointerMove(PointerEventData eventData)
        {
            if (!IsFocused && eventData.delta.sqrMagnitude > 0f) PointerFocused?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke(this);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (visual != null && !Application.isPlaying && normalSprite != null) visual.sprite = normalSprite;
        }
#endif
    }
}
