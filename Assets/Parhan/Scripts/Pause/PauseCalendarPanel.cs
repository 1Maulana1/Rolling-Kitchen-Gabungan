using System.Collections.Generic;
using RollingKitchenParhan.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Pause
{
    /// <summary>Calendar page: day grid, current day, days left, failed days and today's target.</summary>
    public class PauseCalendarPanel : MonoBehaviour
    {
        [Tooltip("Used until a GameManager sets PauseCalendarPanel.Source.")]
        [SerializeField] private GameProgressData fallback;

        [Header("UI")]
        [SerializeField] private RectTransform grid;
        [SerializeField] private Text dayText;
        [SerializeField] private Text remainingText;
        [SerializeField] private Text failedText;
        [SerializeField] private Text targetText;
        [SerializeField] private RectTransform targetFill;

        [Header("Grid")]
        [SerializeField, Min(1)] private int columns = 4;
        [SerializeField] private Vector2 spacing = new Vector2(8f, 8f);

        private static readonly Color Ink = new Color(0.10f, 0.09f, 0.09f);
        private static readonly Color Paper = new Color(0.97f, 0.93f, 0.81f); // opaque: Outline would show through a transparent fill

        /// <summary>Set by the GameManager. Null uses the fallback asset.</summary>
        public static IDayProgress Source { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Source = null;

        private readonly List<GameObject> cells = new List<GameObject>();
        private Font font;

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            int currentDay = GameEconomy.Day;
            int totalDays = GameEconomy.TotalDays;
            int failed = GameEconomy.FailedDays;
            int maxFailed = GameEconomy.MaxFailedDays;
            int target = GameEconomy.DailyTarget;
            int earned = GameEconomy.TodayRevenue;

            Set(dayText, $"HARI {currentDay} / {totalDays}");
            Set(remainingText, $"Sisa {Mathf.Max(0, totalDays - currentDay)} hari");
            Set(failedText, $"Gagal {failed} / {maxFailed}");
            Set(targetText, $"Target hari ini:  {earned} / {target}");
            if (targetFill != null)
                targetFill.anchorMax = new Vector2(target > 0 ? Mathf.Clamp01((float)earned / target) : 0f, 1f);

            BuildGrid(currentDay, totalDays);
        }

        private void BuildGrid(int currentDay, int totalDays)
        {
            foreach (var c in cells) if (c != null) Destroy(c);
            cells.Clear();
            if (grid == null) return;

            int rows = Mathf.CeilToInt(totalDays / (float)columns);
            var size = new Vector2(
                (grid.rect.width - spacing.x * (columns - 1)) / columns,
                (grid.rect.height - spacing.y * (rows - 1)) / rows);

            // Keep cells square when there are few days, and centre the block and its last row.
            size = Vector2.one * Mathf.Min(size.x, size.y);
            float blockHeight = rows * size.y + (rows - 1) * spacing.y;
            float top = (grid.rect.height - blockHeight) * 0.5f;

            for (int day = 1; day <= totalDays; day++)
            {
                int col = (day - 1) % columns, row = (day - 1) / columns;
                var cell = NewRect("Day_" + day, grid);
                cell.anchorMin = cell.anchorMax = cell.pivot = new Vector2(0f, 1f);
                cell.sizeDelta = size;
                int inRow = Mathf.Min(columns, totalDays - row * columns);
                float rowWidth = inRow * size.x + (inRow - 1) * spacing.x;
                float left = (grid.rect.width - rowWidth) * 0.5f;
                cell.anchoredPosition = new Vector2(left + col * (size.x + spacing.x), -(top + row * (size.y + spacing.y)));
                cells.Add(cell.gameObject);

                bool today = day == currentDay;
                DayResult result = day < currentDay ? GameEconomy.GetResultOf(day) : DayResult.None;

                var bg = cell.gameObject.AddComponent<Image>();
                bg.raycastTarget = false;
                bg.color = today ? RKPalette.Gold
                    : result == DayResult.Failed ? new Color(RKPalette.Crimson.r, RKPalette.Crimson.g, RKPalette.Crimson.b, 0.75f)
                    : result == DayResult.Passed ? new Color(RKPalette.Prussian.r, RKPalette.Prussian.g, RKPalette.Prussian.b, 0.8f)
                    : Paper;
                var outline = cell.gameObject.AddComponent<Outline>();
                outline.effectColor = Ink;
                outline.effectDistance = today ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);

                Color text = result == DayResult.None ? Ink : RKPalette.Cream;
                if (!today && day > currentDay) text.a = 0.6f;
                Label(cell, day.ToString(), 34, text, TextAnchor.UpperLeft, new Vector2(8f, 4f));
                string mark = today ? "HARI INI" : result == DayResult.Passed ? "OK" : result == DayResult.Failed ? "X" : "";
                if (mark.Length > 0) Label(cell, mark, today ? 18 : 28, text, TextAnchor.LowerRight, new Vector2(8f, 5f));
            }
        }

        private void Label(RectTransform parent, string value, int size, Color color, TextAnchor anchor, Vector2 pad)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var rt = NewRect("Text", parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = pad;
            rt.offsetMax = -pad;
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = anchor;
            t.text = value;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Set(Text label, string value)
        {
            if (label != null) label.text = value;
        }
    }
}