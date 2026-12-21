using System;
using System.Collections.Generic;
using RollingKitchenParhan.Data;
using RollingKitchenParhan.Economy;
using UnityEngine;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// Ingredient stock, cash and the secret-recipe book for the kitchen scenes.
    /// With "Use Shared Economy" on (default) stock and cash come from GameEconomy, so ingredients
    /// bought at the market (City) appear here and money earned here can be spent at the market.
    /// The HUD only talks to this API.
    /// </summary>
    public class PrototypeKitchenState : MonoBehaviour
    {
        [Serializable]
        public class StockOverride
        {
            public IngredientData ingredient;
            [Min(0)] public int amount = 5;
        }

        [SerializeField] private GameDatabase database;
        [Tooltip("On: stock and cash are shared with the market (GameEconomy). Off: old per-scene prototype stock.")]
        [SerializeField] private bool useSharedEconomy = true;
        [Tooltip("Stock every ingredient starts with. Shared mode: only when this scene is played directly without a save slot (testing).")]
        [SerializeField, Min(0)] private int startingStock = 5;
        [Tooltip("Per-ingredient exceptions, e.g. low Seafood to show the out-of-stock state.")]
        [SerializeField] private List<StockOverride> stockOverrides = new List<StockOverride>();
        [SerializeField] private bool infiniteStock;
        [Tooltip("Ignored in shared mode (GameEconomy.DefaultStartingCash is used).")]
        [SerializeField] private int startingCash;

        private readonly Dictionary<string, int> stock = new Dictionary<string, int>();

        /// <summary>Raised whenever stock or cash changes.</summary>
        public event Action Changed;
        /// <summary>Raised with the cash delta (+ income, - expense).</summary>
        public event Action<int> CashChanged;

        public GameDatabase Database => database;
        public int Cash => useSharedEconomy ? GameEconomy.Cash : localCash;
        public bool UsesSharedEconomy => useSharedEconomy;

        private int localCash;
        /// <summary>
        /// Secret recipes found this session. Shared by every kitchen scene, so a recipe
        /// discovered in the home kitchen (Kitchen-POV) is unlocked in the food truck too.
        /// </summary>
        public RecipeBook RecipeBook => sharedBook ??= new RecipeBook();

        private static RecipeBook sharedBook;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedBook() => sharedBook = null;

        private void Awake()
        {
            if (useSharedEconomy)
            {
                bool newGame = GameEconomy.EnsureStarted();
                if (database != null)
                    foreach (var ing in database.Ingredients) GameEconomy.Inventory.Register(ing);
                // Starter stock only when the kitchen scene is played directly (no save slot chosen, e.g. testing
                // in the Editor). A real new game starts with an empty truck: ingredients come from the market.
                if (newGame && !RollingKitchenParhan.MainMenu.SaveSlotStore.IsValid(RollingKitchenParhan.MainMenu.SaveSlotStore.ActiveSlot)) Restock();
                return;
            }
            localCash = startingCash;
            Restock();
        }

        private void OnEnable()
        {
            if (!useSharedEconomy) return;
            GameEconomy.Inventory.Changed += OnSharedStockChanged;
            GameEconomy.CashChanged += OnSharedCashChanged;
        }

        private void OnDisable()
        {
            if (!useSharedEconomy) return;
            GameEconomy.Inventory.Changed -= OnSharedStockChanged;
            GameEconomy.CashChanged -= OnSharedCashChanged;
        }

        private void OnSharedStockChanged(string id, int amount) => Changed?.Invoke();

        private void OnSharedCashChanged(int delta)
        {
            CashChanged?.Invoke(delta);
            Changed?.Invoke();
        }

        /// <summary>Gives every ingredient the starting stock (shared mode: adds on top of what is owned).</summary>
        public void Restock()
        {
            if (useSharedEconomy)
            {
                var inv = GameEconomy.Inventory;
                if (database != null)
                    foreach (var ing in database.Ingredients)
                        if (ing != null) inv.Add(ing, Mathf.Max(0, startingStock - inv.Get(ing)));
                foreach (var o in stockOverrides)
                    if (o.ingredient != null && inv.Get(o.ingredient) > o.amount) inv.TryConsume(o.ingredient, inv.Get(o.ingredient) - o.amount);
                    else if (o.ingredient != null) inv.Add(o.ingredient, o.amount - inv.Get(o.ingredient));
                Changed?.Invoke();
                return;
            }
            stock.Clear();
            if (database != null)
                foreach (var ing in database.Ingredients)
                    if (ing != null) stock[ing.Id] = startingStock;
            foreach (var o in stockOverrides)
                if (o.ingredient != null) stock[o.ingredient.Id] = o.amount;
            Changed?.Invoke();
        }

        public int GetStock(IngredientData ingredient)
        {
            if (useSharedEconomy) return GameEconomy.Inventory.Get(ingredient);
            return ingredient != null && stock.TryGetValue(ingredient.Id, out int n) ? n : 0;
        }

        public bool IsInStock(IngredientData ingredient) => infiniteStock || GetStock(ingredient) > 0;

        public bool TryConsume(IngredientData ingredient)
        {
            if (ingredient == null) return false;
            if (infiniteStock) return true;
            if (useSharedEconomy) return GameEconomy.Inventory.TryConsume(ingredient); // raises Changed via OnSharedStockChanged
            int n = GetStock(ingredient);
            if (n <= 0) return false;
            stock[ingredient.Id] = n - 1;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Shared mode: income (+) is recorded as sales revenue (GameEconomy.AddRevenue, shown in the
        /// Daily Recap as LastDayRevenue); expenses (-) only change cash.
        /// </summary>
        public void AddCash(int delta)
        {
            if (delta == 0) return;
            if (useSharedEconomy)
            {
                if (delta > 0) GameEconomy.AddRevenue(delta);
                else GameEconomy.AddCash(delta);
                return;
            }
            if (delta > 0 && !warnedLocalRevenue)
            {
                warnedLocalRevenue = true;
                Debug.LogWarning($"[{name}] Use Shared Economy is off: kitchen income goes to local cash and is NOT recorded in GameEconomy / the Daily Recap.", this);
            }
            localCash += delta;
            CashChanged?.Invoke(delta);
            Changed?.Invoke();
        }

        private bool warnedLocalRevenue;
    }
}
