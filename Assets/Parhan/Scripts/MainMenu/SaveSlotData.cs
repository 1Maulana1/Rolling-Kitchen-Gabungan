using System;
using System.Collections.Generic;
using System.IO;
using RollingKitchenParhan.Economy;
using RollingKitchenParhan.Pause;
using UnityEngine;

namespace RollingKitchenParhan.MainMenu
{
    /// <summary>
    /// What one save slot holds for now: the in-game day and when it was saved (real time).
    /// The future GameManager can add fields here; JsonUtility ignores missing ones in old files.
    /// </summary>
    [Serializable]
    public class SaveSlotData
    {
        /// <summary>Satu kelompok bahan: ID bahan, hari beli, jumlah.</summary>
        [Serializable]
        public class ItemBatch
        {
            public string id;
            public int day;
            public int count;
        }

        public int day = 1;
        public long savedAtTicks;

        // Ekonomi (GameEconomy). False di save lama / slot baru: dianggap permainan baru.
        public bool hasEconomy;
        public int cash;
        public List<ItemBatch> pantry = new List<ItemBatch>();
        /// <summary>Jumlah yang sudah dibeli dari pedagang pada hari yang tersimpan.</summary>
        public List<ItemBatch> marketBought = new List<ItemBatch>();

        // TAMBAHAN Siklus Hari & Progres dari versi Maul
        public GamePhase phase = GamePhase.Pagi;
        public int cashAtDayStart;
        public int revenueToday;
        public int failedDays;
        public List<DayResult> dayResults = new List<DayResult>();
        public List<int> dayStars = new List<int>();

        /// <summary>Local real-world time of the last save.</summary>
        public DateTime SavedAt => new DateTime(savedAtTicks, DateTimeKind.Local);
    }

    /// <summary>
    /// Reads and writes the save slots as JSON in Application.persistentDataPath (save_slot_1.json ...).
    /// Slot indices are 0-based in code and shown 1-based to the player.
    /// </summary>
    public static class SaveSlotStore
    {
        public const int SlotCount = 3;

        /// <summary>Slot chosen in the main menu (0-based), -1 if none. The GameManager loads from it.</summary>
        public static int ActiveSlot { get; set; } = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => ActiveSlot = -1;

        public static bool IsValid(int slot) => slot >= 0 && slot < SlotCount;

        public static string PathOf(int slot) => Path.Combine(Application.persistentDataPath, $"save_slot_{slot + 1}.json");

        /// <summary>False if the slot is empty or its file cannot be read (a broken file counts as empty).</summary>
        public static bool TryLoad(int slot, out SaveSlotData data)
        {
            data = null;
            if (!IsValid(slot)) return false;
            string path = PathOf(slot);
            if (!File.Exists(path)) return false;
            try
            {
                data = JsonUtility.FromJson<SaveSlotData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SaveSlotStore: cannot read slot {slot + 1} ({path}): {e.Message}");
                data = null;
            }
            return data != null;
        }

        /// <summary>Writes a fresh day-1 save to the slot and returns it (null if writing failed).</summary>
        public static SaveSlotData CreateNew(int slot)
        {
            var data = new SaveSlotData { day = 1, savedAtTicks = DateTime.Now.Ticks };
            return Write(slot, data) ? data : null;
        }

        public static bool Write(int slot, SaveSlotData data)
        {
            if (!IsValid(slot) || data == null) return false;
            try
            {
                File.WriteAllText(PathOf(slot), JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveSlotStore: cannot write slot {slot + 1}: {e.Message}");
                return false;
            }
        }

        public static bool Delete(int slot)
        {
            if (!IsValid(slot)) return false;
            try
            {
                string path = PathOf(slot);
                if (File.Exists(path)) File.Delete(path);
                if (ActiveSlot == slot) ActiveSlot = -1;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveSlotStore: cannot delete slot {slot + 1}: {e.Message}");
                return false;
            }
        }
    }
}
