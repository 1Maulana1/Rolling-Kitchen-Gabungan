using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RollingKitchenParhan.Data
{
    /// <summary>
    /// How to make a dish: one utensil + a set of 1–5 unique ingredients.
    /// Ingredient order does not matter. A match sends the player into the final QTE,
    /// and a successful QTE produces <see cref="Output"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen (Parhan)/Recipe", fileName = "RCP_New", order = 3)]
    public class RecipeData : GameDataAsset
    {
        public const int MaxIngredients = 5;

        [SerializeField] private CookingUtensilData utensil;
        [SerializeField] private List<IngredientData> ingredients = new List<IngredientData>();
        [SerializeField] private DishData output;

        [Header("Unlocking")]
        [Tooltip("Secret recipes are hidden until discovered in Kitchen Experimentation.")]
        [SerializeField] private bool isSecret;

        [Header("Final QTE")]
        [Tooltip("1 = easiest. Read by the QTE system to pick the length and timing window.")]
        [SerializeField, Range(1, 5)] private int qteDifficulty = 1;

        public override GameIdCategory Category => GameIdCategory.Recipe;
        public CookingUtensilData Utensil => utensil;
        public IReadOnlyList<IngredientData> Ingredients => ingredients;
        public DishData Output => output;
        public bool IsSecret => isSecret;
        public int QteDifficulty => qteDifficulty;

        public string UtensilId => utensil != null ? utensil.Id : null;
        public IEnumerable<string> IngredientIds => ingredients.Where(i => i != null).Select(i => i.Id);

        /// <summary>Order-independent key, e.g. "TOOL_PAN|ING_EGG+ING_RICE".</summary>
        public string MatchKey => BuildMatchKey(UtensilId, IngredientIds);

        public bool Matches(string utensilId, IEnumerable<string> ingredientIds)
        {
            return MatchKey == BuildMatchKey(utensilId, ingredientIds);
        }

        public bool Uses(string ingredientId) => IngredientIds.Contains(ingredientId);

        public static string BuildMatchKey(string utensilId, IEnumerable<string> ingredientIds)
        {
            var sorted = (ingredientIds ?? Enumerable.Empty<string>())
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct()
                .OrderBy(s => s, StringComparer.Ordinal);
            return (utensilId ?? "") + "|" + string.Join("+", sorted);
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (utensil == null) Warn("has no utensil assigned.");
            if (output == null) Warn("has no output dish assigned.");

            int count = ingredients.Count(i => i != null);
            if (count == 0) Warn("has no ingredients.");
            if (count != ingredients.Count) Warn("has an empty ingredient slot.");
            if (count > MaxIngredients) Warn($"uses {count} ingredients; the maximum is {MaxIngredients}.");
            if (utensil != null && count > utensil.MaxIngredients)
                Warn($"uses {count} ingredients but {utensil.Id} holds only {utensil.MaxIngredients}.");

            var dupes = ingredients.Where(i => i != null).GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key.Id);
            foreach (string d in dupes) Warn($"lists {d} more than once. Each ingredient may appear only once.");
        }
#endif
    }
}
