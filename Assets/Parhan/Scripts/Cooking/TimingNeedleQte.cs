using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Cooking
{
    public enum QteGrade { Perfect, Good, Miss }

    public struct QteResult
    {
        public bool Success;
        public int Rounds, Perfect, Good, Miss;
    }

    /// <summary>
    /// "Seasoning Skill Check" from the mechanics guide: a needle sweeps a bar and the
    /// player stops it in the target zone with Space or a click, several rounds in a row.
    /// Grades use time-based windows (Perfect ±80 ms, Good ±150 ms), so zones shrink
    /// visually as the needle speeds up. Fails only when misses exceed maxMisses.
    /// Prototype: driven by unscaled time. Swap in the MusicClock for beat-sync later.
    /// </summary>
    public class TimingNeedleQte : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform goodZone;
        [SerializeField] private RectTransform perfectZone;
        [SerializeField] private RectTransform needle;
        [SerializeField] private Text titleText;
        [SerializeField] private Text calloutText;
        [SerializeField] private Text progressText;
        [SerializeField] private Text hintText;

        [Header("Input")]
        [SerializeField] private KeyCode key = KeyCode.Space;
        [SerializeField] private bool acceptMouseClick = true;

        [Header("Timing (seconds)")]
        [SerializeField] private float leadIn = 0.8f;
        [SerializeField] private float roundGap = 0.35f;
        [Tooltip("Time for one left-to-right sweep at difficulty 1.")]
        [SerializeField] private float baseSweep = 1.3f;
        [SerializeField] private float sweepFasterPerDifficulty = 0.12f;
        [SerializeField] private float minSweep = 0.7f;
        [SerializeField] private float perfectWindow = 0.08f;
        [SerializeField] private float goodWindow = 0.15f;
        [Tooltip("Accessibility: widens (>1) or narrows (<1) both windows.")]
        [SerializeField, Range(0.5f, 2f)] private float windowScale = 1f;
        [SerializeField, Min(0)] private int maxMisses = 1;
        [SerializeField] private float calloutSeconds = 0.4f;

        [Header("Placement")]
        [Tooltip("Screen-pixel offset from the station (reference 1920x1080).")]
        [SerializeField] private Vector2 offsetFromStation = new Vector2(0f, 260f);
        [Tooltip("The panel is kept fully inside this region (e.g. below the customer bubbles, above the station panel). Empty = whole canvas.")]
        [SerializeField] private RectTransform placementArea;

        public bool IsRunning { get; private set; }

        private Coroutine routine;

        private void Awake() => SetVisible(false);

        private void OnDisable()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            IsRunning = false;
            SetVisible(false);
        }

        /// <summary>Starts the QTE above <paramref name="worldAnchor"/>. Calls onDone once.</summary>
        public void Begin(string title, int difficulty, Vector3 worldAnchor, Camera worldCamera, Action<QteResult> onDone)
        {
            if (IsRunning) return;
            PlaceOver(worldAnchor, worldCamera);
            int rounds = 2 + Mathf.CeilToInt(Mathf.Clamp(difficulty, 1, 5) / 2f);
            float sweep = Mathf.Max(minSweep, baseSweep - sweepFasterPerDifficulty * (difficulty - 1));
            if (titleText != null) titleText.text = title;
            routine = StartCoroutine(Run(rounds, sweep, onDone));
        }

        private IEnumerator Run(int rounds, float sweep, Action<QteResult> onDone)
        {
            IsRunning = true;
            SetVisible(true);
            if (hintText != null) hintText.text = acceptMouseClick ? $"[{KeyLabel()}] / KLIK" : $"[{KeyLabel()}]";
            var result = new QteResult { Rounds = rounds };

            for (int r = 0; r < rounds; r++)
            {
                if (progressText != null) progressText.text = $"{r + 1}/{rounds}";
                float target = UnityEngine.Random.Range(0.4f, 0.85f);
                LayoutZones(target, sweep);
                SetNeedle(0f);

                // Telegraph: zone pulses before the needle moves (never drop a QTE without warning).
                ShowCallout(r == 0 ? "SIAP..." : "", RKPalette.Cream);
                float wait = r == 0 ? leadIn : roundGap;
                for (float t = 0; t < wait; t += GamePause.UnscaledDeltaTime)
                {
                    PulseZones(t);
                    yield return null;
                }
                PulseZones(-1f);
                ShowCallout("", RKPalette.Cream);

                QteGrade grade = QteGrade.Miss;
                for (float t = 0; t < sweep * 2f; t += GamePause.UnscaledDeltaTime)
                {
                    float p = Mathf.PingPong(t / sweep, 1f);
                    SetNeedle(p);
                    if (Pressed())
                    {
                        grade = Judge(Mathf.Abs(p - target) * sweep);
                        break;
                    }
                    yield return null;
                }

                if (grade == QteGrade.Perfect) result.Perfect++;
                else if (grade == QteGrade.Good) result.Good++;
                else result.Miss++;

                ShowGrade(grade);
                if (grade == QteGrade.Miss) GameSounds.Play(s => s.wrong);
                else GameSounds.Play(s => s.correct);
                yield return Wait(calloutSeconds);
                if (result.Miss > maxMisses) break;
            }

            result.Success = result.Miss <= maxMisses;
            ShowCallout(result.Success ? "MATANG!" : "GOSONG!", result.Success ? RKPalette.Gold : RKPalette.Crimson);
            yield return Wait(0.6f);

            SetVisible(false);
            IsRunning = false;
            routine = null;
            onDone?.Invoke(result);
        }

        private QteGrade Judge(float secondsOff)
        {
            if (secondsOff <= perfectWindow * windowScale) return QteGrade.Perfect;
            if (secondsOff <= goodWindow * windowScale) return QteGrade.Good;
            return QteGrade.Miss;
        }

        private bool Pressed()
        {
            if (GamePause.IsPaused || ConfirmationModal.AnyOpen) return false;
            return ParhanInput.GetKeyDown(key) || (acceptMouseClick && ParhanInput.GetMouseButtonDown(0));
        }

        private void LayoutZones(float target, float sweep)
        {
            // Window in seconds -> fraction of the bar (needle covers the bar in `sweep` seconds).
            SetZone(goodZone, target, goodWindow * windowScale / sweep);
            SetZone(perfectZone, target, perfectWindow * windowScale / sweep);
        }

        private static void SetZone(RectTransform zone, float center, float halfWidth)
        {
            if (zone == null) return;
            zone.anchorMin = new Vector2(Mathf.Clamp01(center - halfWidth), 0f);
            zone.anchorMax = new Vector2(Mathf.Clamp01(center + halfWidth), 1f);
            zone.offsetMin = zone.offsetMax = Vector2.zero;
        }

        private void SetNeedle(float p)
        {
            if (needle == null) return;
            needle.anchorMin = new Vector2(p, needle.anchorMin.y);
            needle.anchorMax = new Vector2(p, needle.anchorMax.y);
            needle.anchoredPosition = new Vector2(0f, needle.anchoredPosition.y);
        }

        private void PulseZones(float t)
        {
            float a = t < 0f ? 1f : 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 9f));
            foreach (var z in new[] { goodZone, perfectZone })
                if (z != null && z.TryGetComponent(out Graphic g)) { var c = g.color; c.a = a; g.color = c; }
        }

        private void ShowGrade(QteGrade grade)
        {
            switch (grade)
            {
                case QteGrade.Perfect: ShowCallout("PERFECT!", RKPalette.Gold); break;
                case QteGrade.Good: ShowCallout("GOOD!", RKPalette.Tangerine); break;
                default: ShowCallout("MISS", RKPalette.Crimson); break;
            }
        }

        private void ShowCallout(string text, Color color)
        {
            if (calloutText == null) return;
            calloutText.text = text;
            calloutText.color = color;
            if (!string.IsNullOrEmpty(text)) StartCoroutine(Punch(calloutText.rectTransform));
        }

        private static IEnumerator Punch(RectTransform rt)
        {
            for (float t = 0; t < 0.15f; t += GamePause.UnscaledDeltaTime)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, t / 0.15f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += GamePause.UnscaledDeltaTime) yield return null;
        }

        private void PlaceOver(Vector3 worldAnchor, Camera cam)
        {
            if (panel == null || cam == null) return;
            var parent = panel.parent as RectTransform;
            var canvas = panel.GetComponentInParent<Canvas>();
            Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 screen = cam.WorldToScreenPoint(worldAnchor);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCam, out Vector2 local)) return;

            Vector2 pos = local + offsetFromStation;
            Rect area = parent.rect;
            if (placementArea != null)
            {
                var corners = new Vector3[4];
                placementArea.GetWorldCorners(corners);
                Vector2 min = parent.InverseTransformPoint(corners[0]);
                Vector2 max = parent.InverseTransformPoint(corners[2]);
                area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
            Vector2 half = panel.rect.size * 0.5f;
            pos.x = Mathf.Clamp(pos.x, area.xMin + half.x, area.xMax - half.x);
            pos.y = Mathf.Clamp(pos.y, area.yMin + half.y, area.yMax - half.y);
            panel.localPosition = pos;
        }

        private void SetVisible(bool on)
        {
            if (group != null)
            {
                group.alpha = on ? 1f : 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
            if (panel != null) panel.gameObject.SetActive(on);
        }

        private string KeyLabel() => key == KeyCode.Space ? "SPASI" : key.ToString().ToUpperInvariant();
    }
}
