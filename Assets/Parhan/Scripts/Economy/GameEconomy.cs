using System;
using System.Collections.Generic;
using RollingKitchenParhan.Data;
using RollingKitchenParhan.MainMenu;
using RollingKitchenParhan.Pause;
using UnityEngine;

namespace RollingKitchenParhan.Economy
{
    /// <summary>Fase dalam satu hari.</summary>
    public enum GamePhase { Pagi, SiangSore, Malam }

    /// <summary>Status akhir permainan.</summary>
    public enum GameOutcome { Berjalan, Bangkrut, Kalah, Menang }

    /// <summary>
    /// Uang, hari, fase waktu, dan stok bahan yang dibawa antar-scene.
    /// Hidup selama sesi Play; disimpan ke slot aktif lewat <see cref="SaveToActiveSlot"/>.
    ///
    /// Proyek gabungan: bila GameManager versi lokal ada (permainan dimulai dari TitleScreen),
    /// uang, hari, fase, target, dan simpanan dibaca dari dan ditulis ke GameManager itu,
    /// jadi HUD dan menu versi kota selalu sama dengan versi lokal. Tanpa GameManager
    /// (scene Parhan diuji langsung) kelas ini memakai datanya sendiri seperti semula.
    /// Stok bahan (<see cref="Inventory"/>) tetap milik versi Parhan.
    /// </summary>
    public static class GameEconomy
    {
        // ---------- Jembatan ke GameManager versi lokal ----------

        private static RollingKitchen.GameManager hookedGm;
        private static int lastGmMoney;

        /// <summary>GameManager versi lokal, atau null bila tidak ada. Event-nya diteruskan ke event kelas ini.</summary>
        private static RollingKitchen.GameManager Gm
        {
            get
            {
                var gm = RollingKitchen.GameManager.Instance;
                if (gm != hookedGm) Hook(gm);
                return gm;
            }
        }

        public static bool UsesLocalGame => Gm != null;

        private static void Hook(RollingKitchen.GameManager gm)
        {
            if (hookedGm != null)
            {
                hookedGm.MoneyChanged -= OnGmMoney;
                hookedGm.DayChanged -= OnGmDay;
                hookedGm.PhaseChanged -= OnGmPhase;
                hookedGm.GameEnded -= OnGmEnded;
            }
            hookedGm = gm;
            if (gm == null) return;
            lastGmMoney = gm.Money;
            gm.MoneyChanged += OnGmMoney;
            gm.DayChanged += OnGmDay;
            gm.PhaseChanged += OnGmPhase;
            gm.GameEnded += OnGmEnded;
        }

        // GameManager mengirim total uang; event versi Parhan mengirim selisihnya.
        private static void OnGmMoney(int total)
        {
            int delta = total - lastGmMoney;
            lastGmMoney = total;
            CashChanged?.Invoke(delta);
        }

        private static void OnGmDay(int d) => DayChanged?.Invoke(d);
        private static void OnGmPhase(RollingKitchen.GamePhase p) => PhaseChanged?.Invoke((GamePhase)(int)p);
        private static void OnGmEnded(RollingKitchen.GameOutcome o) => GameEnded?.Invoke((GameOutcome)(int)o);

        public const int DefaultStartingCash = 100;
        public const int DefaultTruckCapacity = 50;

        // Aturan progres & target (7 hari / 1 minggu)
        private static int totalDays = 7, dailyTarget = 100, finalTarget = 700, maxFailedDays = 2;
        public static int TotalDays { get { var g = Gm; return g != null ? g.TotalDays : totalDays; } set => totalDays = value; }
        public static int DailyTarget { get { var g = Gm; return g != null ? g.DailyTarget : dailyTarget; } set => dailyTarget = value; }
        public static int FinalTarget { get { var g = Gm; return g != null ? g.FinalTarget : finalTarget; } set => finalTarget = value; }
        public static int MaxFailedDays { get { var g = Gm; return g != null ? g.MaxFailedDays : maxFailedDays; } set => maxFailedDays = value; }

        public const float Star1Threshold = 1.0f;
        public const float Star2Threshold = 1.25f;
        public const float Star3Threshold = 1.5f;
        public const float ThreeStarBonusRate = 0.10f;

        private static readonly PantryInventory inventory = new PantryInventory();
        private static readonly Dictionary<string, int> boughtToday = new Dictionary<string, int>();
        private static readonly List<DayResult> dayResults = new List<DayResult>();
        private static readonly List<int> dayStars = new List<int>();

        private static int cash;
        private static int cashAtDayStart;
        private static int revenueToday;
        private static int day = 1;
        private static int failedDays;
        private static GamePhase phase = GamePhase.Pagi;
        private static GameOutcome outcome = GameOutcome.Berjalan;
        private static int startedSlot = -1;

        public static bool IsStarted { get; private set; }
        public static int Cash { get { var g = Gm; if (g != null) return g.Money; EnsureStarted(); return cash; } }
        public static int Day { get { var g = Gm; if (g != null) return g.Day; EnsureStarted(); return day; } }
        public static GamePhase Phase { get { var g = Gm; if (g != null) return (GamePhase)(int)g.Phase; EnsureStarted(); return phase; } }
        public static GameOutcome Outcome { get { var g = Gm; if (g != null) return (GameOutcome)(int)g.Outcome; EnsureStarted(); return outcome; } }
        public static int TodayRevenue { get { var g = Gm; if (g != null) return g.TodayRevenue; EnsureStarted(); return revenueToday; } }
        public static int TodayNetEarnings { get { var g = Gm; return g != null ? g.TodayEarnings : Cash - cashAtDayStart; } }
        public static int FailedDays { get { var g = Gm; if (g != null) return g.FailedDays; EnsureStarted(); return failedDays; } }
        public static PantryInventory Inventory { get { EnsureStarted(); return inventory; } }
        public static int TruckCapacity { get; set; } = DefaultTruckCapacity;
        public static bool StockFull => Inventory.TotalCount >= TruckCapacity;

        // Data ringkasan hari terakhir untuk ditampilkan di layar Rekap
        public static int LastDayNumber { get; private set; }
        public static int LastDayRevenue { get; private set; }
        public static int LastDayNet { get; private set; }
        public static int LastDayStars { get; private set; }
        public static int LastDayBonus { get; private set; }

        public static event Action<int> CashChanged;
        public static event Action<int> DayChanged;
        public static event Action<GamePhase> PhaseChanged;
        public static event Action<GameOutcome> GameEnded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            IsStarted = false;
            startedSlot = -1;
            cash = cashAtDayStart = revenueToday = 0;
            day = 1;
            failedDays = 0;
            phase = GamePhase.Pagi;
            outcome = GameOutcome.Berjalan;
            boughtToday.Clear();
            dayResults.Clear();
            dayStars.Clear();
            inventory.Clear();
            inventory.Today = 1;
            TruckCapacity = DefaultTruckCapacity;
            totalDays = 7; dailyTarget = 100; finalTarget = 700; maxFailedDays = 2;
            hookedGm = null;
            CashChanged = null;
            DayChanged = null;
            PhaseChanged = null;
            GameEnded = null;
        }

        public static bool EnsureStarted()
        {
            if (IsStarted && startedSlot == SaveSlotStore.ActiveSlot) return false;
            IsStarted = true;
            startedSlot = SaveSlotStore.ActiveSlot;
            day = 1;
            phase = GamePhase.Pagi;
            outcome = GameOutcome.Berjalan;
            revenueToday = 0;
            failedDays = 0;
            boughtToday.Clear();
            dayResults.Clear();
            dayStars.Clear();
            inventory.Clear();

            if (SaveSlotStore.TryLoad(SaveSlotStore.ActiveSlot, out SaveSlotData data))
            {
                if (data.hasEconomy)
                {
                    ReadFrom(data);
                    return false;
                }
                day = Mathf.Max(1, data.day);
            }
            cash = cashAtDayStart = DefaultStartingCash;
            inventory.Today = day;
            return true;
        }

        public static void AddCash(int delta)
        {
            var g = Gm;
            if (g != null) { g.AddMoney(delta); return; }
            EnsureStarted();
            if (delta == 0) return;
            cash += delta;
            CashChanged?.Invoke(delta);
        }

        /// <summary>Dipanggil saat menjual masakan ke pelanggan (dihitung sebagai poin bintang harian).</summary>
        public static void AddRevenue(int amount)
        {
            var g = Gm;
            if (g != null) { g.AddRevenue(amount); return; }
            EnsureStarted();
            if (amount <= 0) return;
            revenueToday += amount;
            AddCash(amount);
        }

        /// <summary>Memajukan fase: Pagi -> SiangSore -> Malam. Setelah Malam, memanggil EndDay().</summary>
        public static void AdvancePhase()
        {
            var g = Gm;
            if (g != null) { g.AdvancePhase(); return; }
            EnsureStarted();
            if (outcome != GameOutcome.Berjalan) return;

            if (phase == GamePhase.Malam)
            {
                EndDay();
                return;
            }
            phase = phase + 1;
            PhaseChanged?.Invoke(phase);
        }

        public static void SetPhase(GamePhase newPhase)
        {
            var g = Gm;
            if (g != null)
            {
                // GameManager hanya bisa maju fase; mundur fase diabaikan.
                while (g.Outcome == RollingKitchen.GameOutcome.Berjalan && (int)g.Phase < (int)newPhase) g.AdvancePhase();
                return;
            }
            EnsureStarted();
            if (phase == newPhase) return;
            phase = newPhase;
            PhaseChanged?.Invoke(phase);
        }

        /// <summary>Menghitung bintang harian (0-3) dari pendapatan hari ini.</summary>
        public static int CalculateStars(int revenue)
        {
            if (DailyTarget <= 0) return 3;
            float ratio = (float)revenue / DailyTarget;
            if (ratio >= Star3Threshold) return 3;
            if (ratio >= Star2Threshold) return 2;
            if (ratio >= Star1Threshold) return 1;
            return 0;
        }

        /// <summary>Menutup hari berjalan, menghitung bintang & bonus, lalu maju ke hari berikutnya.</summary>
        public static List<KeyValuePair<string, int>> EndDay()
        {
            var g = Gm;
            if (g != null)
            {
                LastDayNumber = g.Day;
                g.EndDay();
                LastDayRevenue = g.LastDayRevenue;
                LastDayNet = g.LastDayNet;
                LastDayStars = g.LastDayStars;
                LastDayBonus = g.LastDayBonus;
                var list = new List<KeyValuePair<string, int>>();
                foreach (var s in g.SpoiledToday) if (s.Key != null) list.Add(new KeyValuePair<string, int>(s.Key.displayName, s.Value));
                return list;
            }
            EnsureStarted();
            if (outcome != GameOutcome.Berjalan) return new List<KeyValuePair<string, int>>();

            LastDayNumber = day;
            LastDayRevenue = revenueToday;
            LastDayStars = CalculateStars(revenueToday);
            LastDayBonus = LastDayStars == 3 ? Mathf.RoundToInt(revenueToday * ThreeStarBonusRate) : 0;

            if (LastDayBonus > 0) AddCash(LastDayBonus);
            LastDayNet = cash - cashAtDayStart;

            DayResult result = LastDayStars > 0 ? DayResult.Passed : DayResult.Failed;
            RecordDayHistory(day, result, LastDayStars);
            if (result == DayResult.Failed) failedDays++;

            if (cash < 0)
            {
                Finish(GameOutcome.Bangkrut);
                return new List<KeyValuePair<string, int>>();
            }
            if (failedDays > MaxFailedDays)
            {
                Finish(GameOutcome.Kalah);
                return new List<KeyValuePair<string, int>>();
            }
            if (day >= TotalDays)
            {
                Finish(cash >= FinalTarget ? GameOutcome.Menang : GameOutcome.Kalah);
                return new List<KeyValuePair<string, int>>();
            }

            day++;
            phase = GamePhase.Pagi;
            cashAtDayStart = cash;
            revenueToday = 0;
            boughtToday.Clear();
            inventory.Today = day;

            var spoiled = inventory.RemoveExpired(day);
            DayChanged?.Invoke(day);
            PhaseChanged?.Invoke(phase);
            return spoiled;
        }

        public static List<KeyValuePair<string, int>> SetDay(int newDay)
        {
            EnsureStarted();
            newDay = Mathf.Clamp(newDay, 1, TotalDays);
            if (newDay == day) return new List<KeyValuePair<string, int>>();
            day = newDay;
            inventory.Today = day;
            boughtToday.Clear();
            var spoiled = inventory.RemoveExpired(day);
            DayChanged?.Invoke(day);
            return spoiled;
        }

        public static List<KeyValuePair<string, int>> AdvanceDay() => SetDay(Day + 1);

        public static DayResult GetResultOf(int targetDay) =>
            targetDay >= 1 && targetDay <= dayResults.Count ? dayResults[targetDay - 1] : DayResult.None;

        private static void RecordDayHistory(int targetDay, DayResult result, int stars)
        {
            while (dayResults.Count < targetDay) dayResults.Add(DayResult.None);
            while (dayStars.Count < targetDay) dayStars.Add(0);
            dayResults[targetDay - 1] = result;
            dayStars[targetDay - 1] = stars;
        }

        private static void Finish(GameOutcome finalOutcome)
        {
            outcome = finalOutcome;
            GameEnded?.Invoke(outcome);
        }

        public static int BoughtToday(IngredientData item) =>
            item != null && boughtToday.TryGetValue(item.Id, out int n) ? n : 0;

        public static void RecordPurchase(IngredientData item, int amount = 1)
        {
            if (item == null || amount <= 0) return;
            boughtToday[item.Id] = BoughtToday(item) + amount;
        }

        // ---------- Simpan / Muat ----------

        public static void WriteTo(SaveSlotData data)
        {
            if (data == null) return;
            EnsureStarted();
            data.hasEconomy = true;
            data.day = day;
            data.phase = phase;
            data.cash = cash;
            data.cashAtDayStart = cashAtDayStart;
            data.revenueToday = revenueToday;
            data.failedDays = failedDays;
            data.dayResults = new List<DayResult>(dayResults);
            data.dayStars = new List<int>(dayStars);

            data.pantry = new List<SaveSlotData.ItemBatch>();
            foreach (var kv in inventory.Items)
                foreach (var b in inventory.BatchesOf(kv.Key))
                    data.pantry.Add(new SaveSlotData.ItemBatch { id = kv.Key, day = b.day, count = b.count });

            data.marketBought = new List<SaveSlotData.ItemBatch>();
            foreach (var kv in boughtToday)
                data.marketBought.Add(new SaveSlotData.ItemBatch { id = kv.Key, day = day, count = kv.Value });
        }

        private static void ReadFrom(SaveSlotData data)
        {
            day = Mathf.Clamp(data.day, 1, TotalDays);
            phase = data.phase;
            cash = data.cash;
            cashAtDayStart = data.cashAtDayStart > 0 ? data.cashAtDayStart : cash;
            revenueToday = data.revenueToday;
            failedDays = data.failedDays;

            dayResults.Clear();
            if (data.dayResults != null) dayResults.AddRange(data.dayResults);
            dayStars.Clear();
            if (data.dayStars != null) dayStars.AddRange(data.dayStars);

            inventory.Clear();
            inventory.Today = day;
            boughtToday.Clear();
            if (data.pantry != null)
                foreach (var b in data.pantry) inventory.Add(b.id, b.count, b.day);
            if (data.marketBought != null)
                foreach (var b in data.marketBought)
                    if (b.day == day && !string.IsNullOrEmpty(b.id)) boughtToday[b.id] = b.count;
        }

        public static bool SaveToActiveSlot()
        {
            var g = Gm;
            if (g != null) return g.SaveCurrent();
            int slot = SaveSlotStore.ActiveSlot;
            if (!SaveSlotStore.IsValid(slot) || !IsStarted) return false;
            if (!SaveSlotStore.TryLoad(slot, out SaveSlotData data)) data = new SaveSlotData();
            WriteTo(data);
            data.savedAtTicks = DateTime.Now.Ticks;
            return SaveSlotStore.Write(slot, data);
        }
    }
}