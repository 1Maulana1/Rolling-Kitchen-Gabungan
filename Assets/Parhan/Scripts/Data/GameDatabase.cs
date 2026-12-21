using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RollingKitchenParhan.Data
{
    /// <summary>
    /// One asset that lists all content and answers lookups by ID.
    /// Right-click the asset header (or use the ⋮ menu) for "Auto-Fill From Project" and "Validate".
    /// </summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen (Parhan)/Game Database", fileName = "GameDatabase", order = -10)]
    public class GameDatabase : ScriptableObject
    {
        [SerializeField] private List<IngredientData> ingredients = new List<IngredientData>();
        [SerializeField] private List<CookingUtensilData> utensils = new List<CookingUtensilData>();
        [SerializeField] private List<DishData> dishes = new List<DishData>();
        [SerializeField] private List<RecipeData> recipes = new List<RecipeData>();

        private Dictionary<string, IngredientData> ingredientById;
        private Dictionary<string, CookingUtensilData> utensilById;
        private Dictionary<string, DishData> dishById;
        private Dictionary<string, RecipeData> recipeById;
        private Dictionary<string, RecipeData> recipeByKey;

        public IReadOnlyList<IngredientData> Ingredients => ingredients;
        public IReadOnlyList<CookingUtensilData> Utensils => utensils;
        public IReadOnlyList<DishData> Dishes => dishes;
        public IReadOnlyList<RecipeData> Recipes => recipes;

        // ---------- Lookups ----------

        public IngredientData GetIngredient(string id) { Build(); return Get(ingredientById, id); }
        public CookingUtensilData GetUtensil(string id) { Build(); return Get(utensilById, id); }
        public DishData GetDish(string id) { Build(); return Get(dishById, id); }
        public RecipeData GetRecipe(string id) { Build(); return Get(recipeById, id); }

        /// <summary>Recipe whose utensil and ingredient set match exactly (order ignored), or null.</summary>
        public RecipeData FindRecipe(string utensilId, IEnumerable<string> ingredientIds)
        {
            Build();
            return Get(recipeByKey, RecipeData.BuildMatchKey(utensilId, ingredientIds));
        }

        public RecipeData FindRecipe(CookingUtensilData utensil, IEnumerable<IngredientData> placed)
        {
            if (utensil == null || placed == null) return null;
            return FindRecipe(utensil.Id, placed.Where(i => i != null).Select(i => i.Id));
        }

        public IEnumerable<RecipeData> RecipesFor(string utensilId) => recipes.Where(r => r != null && r.UtensilId == utensilId);

        public IEnumerable<RecipeData> RecipesProducing(string dishId) => recipes.Where(r => r != null && r.Output != null && r.Output.Id == dishId);

        /// <summary>Call after changing assets at runtime (rarely needed).</summary>
        public void Invalidate() => ingredientById = null;

        private static T Get<T>(Dictionary<string, T> map, string key) where T : class
        {
            return key != null && map.TryGetValue(key, out T value) ? value : null;
        }

        private void Build()
        {
            if (ingredientById != null) return;
            ingredientById = ToMap(ingredients);
            utensilById = ToMap(utensils);
            dishById = ToMap(dishes);
            recipeById = ToMap(recipes);
            recipeByKey = new Dictionary<string, RecipeData>();
            foreach (var r in recipes)
                if (r != null && !recipeByKey.ContainsKey(r.MatchKey)) recipeByKey.Add(r.MatchKey, r);
        }

        private static Dictionary<string, T> ToMap<T>(List<T> list) where T : GameDataAsset
        {
            var map = new Dictionary<string, T>();
            foreach (var item in list)
                if (item != null && !string.IsNullOrEmpty(item.Id) && !map.ContainsKey(item.Id)) map.Add(item.Id, item);
            return map;
        }

        private void OnEnable() => Invalidate();

        // ---------- Validation ----------

        /// <summary>Returns a list of problems; empty means the data is consistent.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            CheckList(ingredients, GameIdCategory.Ingredient, problems);
            CheckList(utensils, GameIdCategory.Utensil, problems);
            CheckList(dishes, GameIdCategory.Dish, problems);
            CheckList(recipes, GameIdCategory.Recipe, problems);

            var seenKeys = new Dictionary<string, RecipeData>();
            foreach (var r in recipes.Where(r => r != null))
            {
                if (r.Utensil == null) problems.Add($"{r.Id}: no utensil.");
                else if (!utensils.Contains(r.Utensil)) problems.Add($"{r.Id}: utensil {r.Utensil.Id} is not in the database.");

                if (r.Output == null) problems.Add($"{r.Id}: no output dish.");
                else if (!dishes.Contains(r.Output)) problems.Add($"{r.Id}: dish {r.Output.Id} is not in the database.");

                int count = r.Ingredients.Count(i => i != null);
                if (count == 0 || count > RecipeData.MaxIngredients) problems.Add($"{r.Id}: has {count} ingredients (allowed 1–{RecipeData.MaxIngredients}).");
                if (r.Ingredients.Any(i => i == null)) problems.Add($"{r.Id}: has an empty ingredient slot.");
                foreach (var i in r.Ingredients.Where(i => i != null && !ingredients.Contains(i)))
                    problems.Add($"{r.Id}: ingredient {i.Id} is not in the database.");

                if (seenKeys.TryGetValue(r.MatchKey, out var other))
                    problems.Add($"{r.Id} and {other.Id} use the same utensil and ingredients ({r.MatchKey}); the second can never be cooked.");
                else seenKeys.Add(r.MatchKey, r);
            }

            foreach (var d in dishes.Where(d => d != null && !RecipesProducing(d.Id).Any()))
                problems.Add($"{d.Id}: no recipe produces this dish.");

            return problems;
        }

        private static void CheckList<T>(List<T> list, GameIdCategory category, List<string> problems) where T : GameDataAsset
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                if (item == null) { problems.Add($"{category} list: slot {i} is empty."); continue; }
                if (string.IsNullOrEmpty(item.Id)) { problems.Add($"{category} '{item.name}': no ID."); continue; }
                if (!seen.Add(item.Id)) problems.Add($"{category} ID '{item.Id}' is used by more than one asset.");
                if (!GameIds.IsRegistered(category, item.Id)) problems.Add($"{category} ID '{item.Id}' is not listed in GameIds.");
            }
            foreach (string id in GameIds.AllOf(category).Where(id => !seen.Contains(id)))
                problems.Add($"{category} ID '{id}' is in GameIds but has no asset in the database.");
        }

#if UNITY_EDITOR
        private void OnValidate() => Invalidate();

        [ContextMenu("Validate")]
        private void ValidateAndLog()
        {
            var problems = Validate();
            if (problems.Count == 0) Debug.Log($"[GameDatabase] OK: {ingredients.Count} ingredients, {utensils.Count} utensils, {dishes.Count} dishes, {recipes.Count} recipes.", this);
            else foreach (string p in problems) Debug.LogWarning("[GameDatabase] " + p, this);
        }

        [ContextMenu("Auto-Fill From Project")]
        private void AutoFill()
        {
            UnityEditor.Undo.RecordObject(this, "Auto-Fill Game Database");
            ingredients = FindAll<IngredientData>();
            utensils = FindAll<CookingUtensilData>();
            dishes = FindAll<DishData>();
            recipes = FindAll<RecipeData>();
            Invalidate();
            UnityEditor.EditorUtility.SetDirty(this);
            ValidateAndLog();
        }

        private static List<T> FindAll<T>() where T : GameDataAsset
        {
            return UnityEditor.AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<T>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null)
                .OrderBy(a => a.Id, System.StringComparer.Ordinal)
                .ToList();
        }
#endif
    }
}
