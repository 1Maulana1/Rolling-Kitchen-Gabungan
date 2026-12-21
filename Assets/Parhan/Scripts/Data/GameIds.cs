using System;

namespace RollingKitchenParhan.Data
{
    public enum GameIdCategory { Ingredient, Utensil, Recipe, Dish, Stall }

    /// <summary>
    /// Central list of every content ID. Code should reference these constants
    /// (e.g. GameIds.Ingredient.Egg) instead of typing raw strings. When you add
    /// a new asset, add its ID here first; the Inspector dropdown and the
    /// validation warnings read from these lists.
    /// IDs are saved in save files, so never rename an ID once it ships.
    /// </summary>
    public static class GameIds
    {
        public static class Ingredient
        {
            public const string Egg = "ING_EGG";
            public const string Chicken = "ING_CHICKEN";
            public const string Rice = "ING_RICE";
            public const string Beef = "ING_BEEF";
            public const string Seafood = "ING_SEAFOOD";
            public const string Santan = "ING_SANTAN";
            public const string Bumbu = "ING_BUMBU";
            public const string Sambal = "ING_SAMBAL";

            public static readonly string[] All = { Egg, Chicken, Rice, Beef, Seafood, Santan, Bumbu, Sambal };
        }

        public static class Utensil
        {
            public const string Pan = "TOOL_PAN";
            public const string Pot = "TOOL_POT";

            public static readonly string[] All = { Pan, Pot };
        }

        /// <summary>How a dish is made (ingredients + utensil). Unlock state is keyed by these.</summary>
        public static class Recipe
        {
            // Pan
            public const string FriedRice = "RCP_FRIED_RICE";
            public const string SambalFriedChicken = "RCP_SAMBAL_FRIED_CHICKEN";
            public const string SeafoodFriedRice = "RCP_SEAFOOD_FRIED_RICE";       // secret
            public const string SpicyBeefStirFry = "RCP_SPICY_BEEF_STIR_FRY";      // secret
            // Pot
            public const string ChickenCurry = "RCP_CHICKEN_CURRY";
            public const string ChickenPorridge = "RCP_CHICKEN_PORRIDGE";
            public const string BeefRendang = "RCP_BEEF_RENDANG";                  // secret

            public static readonly string[] All =
            {
                FriedRice, SambalFriedChicken, SeafoodFriedRice, SpicyBeefStirFry,
                ChickenCurry, ChickenPorridge, BeefRendang
            };
        }

        /// <summary>What gets served and sold. Prices, icons and sales stats are keyed by these.</summary>
        public static class Dish
        {
            public const string FriedRice = "DISH_FRIED_RICE";
            public const string SambalFriedChicken = "DISH_SAMBAL_FRIED_CHICKEN";
            public const string SeafoodFriedRice = "DISH_SEAFOOD_FRIED_RICE";
            public const string SpicyBeefStirFry = "DISH_SPICY_BEEF_STIR_FRY";
            public const string ChickenCurry = "DISH_CHICKEN_CURRY";
            public const string ChickenPorridge = "DISH_CHICKEN_PORRIDGE";
            public const string BeefRendang = "DISH_BEEF_RENDANG";

            public static readonly string[] All =
            {
                FriedRice, SambalFriedChicken, SeafoodFriedRice, SpicyBeefStirFry,
                ChickenCurry, ChickenPorridge, BeefRendang
            };
        }

        /// <summary>Market stalls in Pasar Kota.</summary>
        public static class Stall
        {
            public const string Produce = "STALL_PRODUCE";
            public const string Butcher = "STALL_BUTCHER";
            public const string Seafood = "STALL_SEAFOOD";
            public const string Spices = "STALL_SPICES";
            public const string Specialty = "STALL_SPECIALTY";

            public static readonly string[] All = { Produce, Butcher, Seafood, Spices, Specialty };
        }

        public static string Prefix(GameIdCategory category)
        {
            switch (category)
            {
                case GameIdCategory.Ingredient: return "ING_";
                case GameIdCategory.Utensil: return "TOOL_";
                case GameIdCategory.Recipe: return "RCP_";
                case GameIdCategory.Stall: return "STALL_";
                default: return "DISH_";
            }
        }

        public static string[] AllOf(GameIdCategory category)
        {
            switch (category)
            {
                case GameIdCategory.Ingredient: return Ingredient.All;
                case GameIdCategory.Utensil: return Utensil.All;
                case GameIdCategory.Recipe: return Recipe.All;
                case GameIdCategory.Stall: return Stall.All;
                default: return Dish.All;
            }
        }

        public static bool IsRegistered(GameIdCategory category, string id)
        {
            return !string.IsNullOrEmpty(id) && Array.IndexOf(AllOf(category), id) >= 0;
        }
    }
}
