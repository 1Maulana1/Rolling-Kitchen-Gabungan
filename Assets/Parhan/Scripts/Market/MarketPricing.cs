using System.Collections.Generic;
using RollingKitchenParhan.Data;
using RollingKitchenParhan.Economy;
using UnityEngine;

namespace RollingKitchenParhan.Market
{
    /// <summary>
    /// Aturan pasar harian (dipindahkan dari Market.cs projek Rolling-Kitchen-2026-12-03).
    /// Tiap pedagang punya stok terbatas per bahan per hari: acak tapi tetap untuk (bahan, hari), jadi membuka
    /// lapak lagi di hari yang sama memberi angka yang sama. Harga mengikuti sisa stok: makin sedikit, makin mahal;
    /// tiap pembelian mengurangi stok sehingga harga naik. Tiap lapak kadang memberi diskon langganan.
    /// </summary>
    public static class MarketPricing
    {
        // Stok awal pedagang per bahan per hari.
        public const int MinVendorStock = 3;
        public const int MaxVendorStock = 10;

        // Pengali harga dasar: sisa 1 = paling mahal, sisa MaxVendorStock = paling murah.
        public const float ScarceMultiplier = 1.4f;
        public const float PlentyMultiplier = 0.75f;

        // Jumlah jenis bahan maksimal yang dijual satu lapak per hari (dipilih acak bila daftar dagangan lebih panjang).
        public const int StockPerVendor = 5;

        // Diskon langganan: peluang per lapak per hari untuk memotong harga.
        public const float DiscountChance = 0.2f;
        public const float MinDiscount = 0.10f;
        public const float MaxDiscount = 0.20f;

        public enum BuyResult { Ok, SoldOut, NotEnoughCash, TruckFull, Invalid }

        /// <summary>Stok yang dibawa pedagang di awal hari.</summary>
        public static int OpeningStock(IngredientData item, int day)
        {
            if (item == null) return 0;
            var rng = new System.Random(StableHash(item.Id) * 7919 + day);
            return rng.Next(MinVendorStock, MaxVendorStock + 1);
        }

        /// <summary>Sisa stok pedagang: stok awal dikurangi yang sudah dibeli pemain hari itu.</summary>
        public static int VendorStock(IngredientData item, int day)
        {
            int stock = OpeningStock(item, day);
            if (GameEconomy.Day == day) stock -= GameEconomy.BoughtToday(item);
            return Mathf.Max(0, stock);
        }

        /// <summary>Harga satu unit pada sisa stok tertentu (minimal 1). Stok 0 dihargai seperti sisa 1.</summary>
        public static int PriceAtStock(IngredientData item, int stock)
        {
            if (item == null) return 0;
            float t = Mathf.InverseLerp(1, MaxVendorStock, Mathf.Max(1, stock));
            float mult = Mathf.Lerp(ScarceMultiplier, PlentyMultiplier, t);
            return Mathf.Max(1, Mathf.RoundToInt(item.BasePrice * mult));
        }

        /// <summary>Harga sekarang (mengikuti sisa stok), sebelum diskon.</summary>
        public static int GetPrice(IngredientData item, int day) => PriceAtStock(item, VendorStock(item, day));

        /// <summary>+1 naik, -1 turun, 0 tetap/hari pertama: harga buka hari ini dibanding kemarin.</summary>
        public static int GetTrend(IngredientData item, int day)
        {
            if (day <= 1) return 0;
            int today = PriceAtStock(item, OpeningStock(item, day));
            int yesterday = PriceAtStock(item, OpeningStock(item, day - 1));
            return today > yesterday ? 1 : today < yesterday ? -1 : 0;
        }

        /// <summary>Potongan harga lapak ini hari ini (0 bila tidak ada), dibulatkan ke 5%.</summary>
        public static float DiscountFor(MarketStallData stall, int day)
        {
            if (stall == null) return 0f;
            var rng = new System.Random(day * 6151 + StableHash(stall.Id) * 97 + 3);
            if (rng.NextDouble() >= DiscountChance) return 0f;
            float d = MinDiscount + (float)rng.NextDouble() * (MaxDiscount - MinDiscount);
            return Mathf.Round(d * 20f) / 20f;
        }

        /// <summary>Harga yang dibayar pemain: harga sekarang dikurangi diskon lapak.</summary>
        public static int GetSalePrice(MarketStallData stall, IngredientData item, int day)
        {
            int price = GetPrice(item, day);
            float d = DiscountFor(stall, day);
            return d > 0f ? Mathf.Max(1, Mathf.RoundToInt(price * (1f - d))) : price;
        }

        /// <summary>Bahan yang dijual lapak ini hari ini (subset acak bila dagangannya lebih dari StockPerVendor).</summary>
        public static List<IngredientData> StockFor(MarketStallData stall, int day)
        {
            var pool = new List<IngredientData>();
            if (stall == null) return pool;
            foreach (var item in stall.Goods)
                if (item != null && !pool.Contains(item)) pool.Add(item);
            if (pool.Count <= StockPerVendor) return pool;

            var rng = new System.Random(day * 104729 + StableHash(stall.Id) * 31 + 7);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            pool.RemoveRange(StockPerVendor, pool.Count - StockPerVendor);
            return pool;
        }

        /// <summary>Beli satu unit bahan dari lapak ini.</summary>
        public static BuyResult TryBuy(MarketStallData stall, IngredientData item)
        {
            if (item == null) return BuyResult.Invalid;
            int day = GameEconomy.Day;
            if (VendorStock(item, day) <= 0) return BuyResult.SoldOut;
            if (GameEconomy.StockFull) return BuyResult.TruckFull;

            int cost = GetSalePrice(stall, item, day);
            if (GameEconomy.Cash < cost) return BuyResult.NotEnoughCash;

            GameEconomy.RecordPurchase(item);
            GameEconomy.AddCash(-cost);
            GameEconomy.Inventory.Add(item, 1);
            return BuyResult.Ok;
        }

        // Hash yang stabil antar-sesi (string.GetHashCode tidak stabil).
        private static int StableHash(string s)
        {
            unchecked
            {
                int h = 17;
                if (s != null) foreach (char c in s) h = h * 31 + c;
                return h;
            }
        }
    }
}
