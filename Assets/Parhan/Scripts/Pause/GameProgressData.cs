using System.Collections.Generic;
using UnityEngine;

namespace RollingKitchenParhan.Pause
{
    public enum DayResult { None, Passed, Failed }

    /// <summary>What the calendar shows. The future GameManager can implement this and set PauseCalendarPanel.Source.</summary>
    public interface IDayProgress
    {
        int CurrentDay { get; }
        int TotalDays { get; }
        int FailedDays { get; }
        int MaxFailedDays { get; }
        int TodayTarget { get; }
        int TodayEarned { get; }
        DayResult ResultOf(int day);
    }

    /// <summary>Placeholder progress, editable in the Inspector, used until a GameManager exists.</summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen (Parhan)/Prototype Progress", fileName = "PrototypeProgress", order = 20)]
    public class GameProgressData : ScriptableObject, IDayProgress
    {
        [SerializeField, Min(1)] private int currentDay = 1;
        [SerializeField, Min(1)] private int totalDays = 7;
        [SerializeField, Min(0)] private int maxFailedDays = 5;
        [SerializeField, Min(0)] private int todayTarget = 100;
        [SerializeField] private int todayEarned;
        [Tooltip("Result of day 1, 2, 3...")]
        [SerializeField] private List<DayResult> results = new List<DayResult>();

        public int CurrentDay => Mathf.Clamp(currentDay, 1, totalDays);
        public int TotalDays => totalDays;
        public int MaxFailedDays => maxFailedDays;
        public int TodayTarget => todayTarget;
        public int TodayEarned => todayEarned;

        public int FailedDays
        {
            get
            {
                int n = 0;
                for (int day = 1; day < CurrentDay; day++)
                    if (ResultOf(day) == DayResult.Failed) n++;
                return n;
            }
        }

        public DayResult ResultOf(int day) => day >= 1 && day <= results.Count ? results[day - 1] : DayResult.None;
    }
}
