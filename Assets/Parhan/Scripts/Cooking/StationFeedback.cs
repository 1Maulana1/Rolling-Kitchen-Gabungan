using System.Collections;
using UnityEngine;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// Visual juice for a CookingStation: warm highlight while an ingredient hovers it,
    /// a scale bounce when one lands, and a red shake when a drop is rejected.
    /// Scales the station root, so keep the root centred on the utensil.
    /// </summary>
    [RequireComponent(typeof(CookingStation))]
    public class StationFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Color highlightColor = new Color(1f, 0.92f, 0.65f, 1f);
        [SerializeField] private Color rejectColor = new Color(1f, 0.5f, 0.5f, 1f);
        [SerializeField] private float bounceScale = 1.12f;
        [SerializeField] private float bounceDuration = 0.22f;
        [SerializeField] private float shakeDuration = 0.25f;
        [SerializeField] private float shakeDistance = 0.15f;

        private Vector3 baseScale;
        private Vector3 basePosition;
        private bool highlighted;
        private Coroutine running;

        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            baseScale = transform.localScale;
            basePosition = transform.localPosition;
        }

        private void OnDisable() => ResetVisual();

        public void SetHighlight(bool on)
        {
            highlighted = on;
            if (running == null && visual != null) visual.color = on ? highlightColor : Color.white;
        }

        public void Bounce() => Play(BounceRoutine());
        public void Reject() => Play(ShakeRoutine());

        private void Play(IEnumerator routine)
        {
            if (!isActiveAndEnabled) return;
            if (running != null) StopCoroutine(running);
            ResetVisual();
            running = StartCoroutine(routine);
        }

        private IEnumerator BounceRoutine()
        {
            if (visual != null) visual.color = highlightColor;
            for (float t = 0; t < bounceDuration; t += Time.unscaledDeltaTime)
            {
                float k = 1f + (bounceScale - 1f) * Mathf.Sin(t / bounceDuration * Mathf.PI);
                transform.localScale = baseScale * k;
                yield return null;
            }
            Finish();
        }

        private IEnumerator ShakeRoutine()
        {
            if (visual != null) visual.color = rejectColor;
            for (float t = 0; t < shakeDuration; t += Time.unscaledDeltaTime)
            {
                float falloff = 1f - t / shakeDuration;
                transform.localPosition = basePosition + Vector3.right * (Mathf.Sin(t * 70f) * shakeDistance * falloff);
                yield return null;
            }
            Finish();
        }

        private void Finish()
        {
            running = null;
            ResetVisual();
        }

        private void ResetVisual()
        {
            transform.localScale = baseScale;
            transform.localPosition = basePosition;
            if (visual != null) visual.color = highlighted ? highlightColor : Color.white;
        }
    }
}
