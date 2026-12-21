using System;
using System.Collections.Generic;
using RollingKitchenParhan.Data;

namespace RollingKitchenParhan.Economy
{
    /// <summary>
    /// Stok bahan pemain (dipindahkan dari sistem Inventory projek Rolling-Kitchen-2026-12-03).
    /// Dicatat per kelompok hari beli supaya bahan bisa basi; pemakaian mengambil kelompok tertua dulu (FIFO).
    /// Kuncinya ID bahan (GameIds), jadi aman disimpan ke file save.
    /// </summary>
    public class PantryInventory
    {
        /// <summary>Satu kelompok bahan yang dibeli di hari yang sama.</summary>
        [Serializable]
        public struct Batch
        {
            public int day;
            public int count;
        }

        private readonly Dictionary<string, List<Batch>> stock = new Dictionary<string, List<Batch>>();
        private readonly Dictionary<string, IngredientData> known = new Dictionary<string, IngredientData>();

        /// <summary>Hari beli yang dipakai Add tanpa hari. Diatur GameEconomy.</summary>
        public int Today { get; set; } = 1;

        /// <summary>Dipanggil dengan (ID bahan, jumlah baru).</summary>
        public event Action<string, int> Changed;

        /// <summary>Semua ID bahan yang stoknya lebih dari 0, dengan jumlah totalnya.</summary>
        public IEnumerable<KeyValuePair<string, int>> Items
        {
            get
            {
                foreach (var kv in stock)
                {
                    int n = Sum(kv.Value);
                    if (n > 0) yield return new KeyValuePair<string, int>(kv.Key, n);
                }
            }
        }

        /// <summary>Jumlah semua unit bahan (untuk batas kapasitas truk).</summary>
        public int TotalCount
        {
            get
            {
                int n = 0;
                foreach (var kv in stock) n += Sum(kv.Value);
                return n;
            }
        }

        /// <summary>Kenalkan data bahan (dipakai untuk umur basi bahan yang dimuat dari save).</summary>
        public void Register(IngredientData item)
        {
            if (item != null && !string.IsNullOrEmpty(item.Id)) known[item.Id] = item;
        }

        public IReadOnlyList<Batch> BatchesOf(string id) =>
            id != null && stock.TryGetValue(id, out var list) ? list : (IReadOnlyList<Batch>)Array.Empty<Batch>();

        public int Get(string id) => id != null && stock.TryGetValue(id, out var list) ? Sum(list) : 0;
        public int Get(IngredientData item) => item != null ? Get(item.Id) : 0;

        public bool Has(IngredientData item, int amount = 1) => Get(item) >= amount;

        public void Add(IngredientData item, int amount)
        {
            if (item == null) return;
            Register(item);
            Add(item.Id, amount, Today);
        }

        /// <summary>Tambah stok dengan hari beli tertentu (dipakai saat memuat simpanan).</summary>
        public void Add(string id, int amount, int day)
        {
            if (string.IsNullOrEmpty(id) || amount <= 0) return;
            if (!stock.TryGetValue(id, out var list)) stock[id] = list = new List<Batch>();

            int i = list.FindIndex(b => b.day == day);
            if (i >= 0) list[i] = new Batch { day = day, count = list[i].count + amount };
            else
            {
                list.Add(new Batch { day = day, count = amount });
                list.Sort((a, b) => a.day.CompareTo(b.day));
            }
            Changed?.Invoke(id, Sum(list));
        }

        /// <summary>Kurangi stok (kelompok tertua dulu); false (dan tidak berubah) bila stok kurang.</summary>
        public bool TryConsume(IngredientData item, int amount = 1)
        {
            if (item == null || amount <= 0 || !Has(item, amount)) return false;
            var list = stock[item.Id];
            while (amount > 0)
            {
                var b = list[0];
                int take = Math.Min(amount, b.count);
                amount -= take;
                b.count -= take;
                if (b.count <= 0) list.RemoveAt(0);
                else list[0] = b;
            }
            Changed?.Invoke(item.Id, Sum(list));
            return true;
        }

        /// <summary>Hari terakhir kelompok ini masih bisa dipakai (int.MaxValue = tidak basi).</summary>
        public int LastUsableDay(string id, int boughtDay)
        {
            int life = known.TryGetValue(id, out var data) && data != null ? data.ShelfLifeDays : 0;
            return life > 0 ? boughtDay + life - 1 : int.MaxValue;
        }

        /// <summary>Jumlah unit bahan ini yang basi setelah hari tertentu berakhir.</summary>
        public int CountExpiringAfter(IngredientData item, int day)
        {
            if (item == null) return 0;
            int n = 0;
            foreach (var b in BatchesOf(item.Id))
                if (LastUsableDay(item.Id, b.day) <= day) n += b.count;
            return n;
        }

        /// <summary>Buang semua kelompok yang sudah lewat umurnya pada hari ini. Mengembalikan (ID, jumlah) yang dibuang.</summary>
        public List<KeyValuePair<string, int>> RemoveExpired(int today)
        {
            var removed = new List<KeyValuePair<string, int>>();
            foreach (var kv in stock)
            {
                int gone = 0;
                string id = kv.Key;
                kv.Value.RemoveAll(b =>
                {
                    bool old = LastUsableDay(id, b.day) < today;
                    if (old) gone += b.count;
                    return old;
                });
                if (gone > 0) removed.Add(new KeyValuePair<string, int>(id, gone));
            }
            foreach (var r in removed) Changed?.Invoke(r.Key, Get(r.Key));
            return removed;
        }

        public void Clear()
        {
            var keys = new List<string>(stock.Keys);
            stock.Clear();
            foreach (var k in keys) Changed?.Invoke(k, 0);
        }

        private static int Sum(List<Batch> list)
        {
            int n = 0;
            foreach (var b in list) n += b.count;
            return n;
        }
    }
}
