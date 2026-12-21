using System.Collections.Generic;
using System.Linq;
using RollingKitchenParhan.Data;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RollingKitchenParhan.Cooking
{
    public enum CookResult { NoUtensil, NoIngredients, NoMatchingRecipe, RecipeLocked, ReadyForQte }

    /// <summary>
    /// A Pan or Pot on the counter. Holds the placed ingredients, swaps the Empty/Full
    /// sprite, and on Cook looks up the matching recipe and raises onReadyForQte.
    /// The QTE system listens to that event and calls Complete() with the result.
    /// </summary>
    public class CookingStation : MonoBehaviour
    {
        [SerializeField] private GameDatabase database;
        [SerializeField] private CookingUtensilData utensil;

        [Header("Visual (assign one)")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Image uiImage;

        [Header("Mode")]
        [Tooltip("On in Kitchen Experimentation: locked secret recipes can be attempted (and unlocked on success).")]
        [SerializeField] private bool experimentMode;

        [Header("Events")]
        public UnityEvent<IngredientData> onIngredientAdded;
        public UnityEvent<IngredientData> onIngredientRejected;
        public UnityEvent<RecipeData> onReadyForQte;
        public UnityEvent onNoMatchingRecipe;
        public UnityEvent<DishData> onDishCooked;
        public UnityEvent<RecipeData> onSecretRecipeUnlocked;
        public UnityEvent onCookFailed;

        private readonly List<IngredientData> placed = new List<IngredientData>();

        /// <summary>Set by the GameManager / save system. If null, secret recipes count as locked.</summary>
        public RecipeBook RecipeBook { get; set; }

        public CookingUtensilData Utensil => utensil;
        public IReadOnlyList<IngredientData> Placed => placed;
        public UtensilState State => placed.Count > 0 ? UtensilState.Full : UtensilState.Empty;
        public RecipeData PendingRecipe { get; private set; }
        public bool IsCooking => PendingRecipe != null;
        public bool ExperimentMode { get => experimentMode; set => experimentMode = value; }

        private void Awake() => RefreshVisual();

        public bool TryAddIngredient(IngredientData ingredient)
        {
            bool ok = ingredient != null && utensil != null && !IsCooking
                      && placed.Count < utensil.MaxIngredients && !placed.Contains(ingredient);
            if (!ok)
            {
                onIngredientRejected?.Invoke(ingredient);
                return false;
            }
            placed.Add(ingredient);
            RefreshVisual();
            onIngredientAdded?.Invoke(ingredient);
            return true;
        }

        public bool TryAddIngredient(string ingredientId)
        {
            return TryAddIngredient(database != null ? database.GetIngredient(ingredientId) : null);
        }

        /// <summary>Checks the placed set against the recipes. On a match, raises onReadyForQte.</summary>
        public CookResult TryCook(out RecipeData recipe)
        {
            recipe = null;
            if (utensil == null || database == null) return CookResult.NoUtensil;
            if (IsCooking) { recipe = PendingRecipe; return CookResult.ReadyForQte; }
            if (placed.Count == 0) return CookResult.NoIngredients;

            recipe = database.FindRecipe(utensil, placed);
            if (recipe == null)
            {
                onNoMatchingRecipe?.Invoke();
                return CookResult.NoMatchingRecipe;
            }

            bool available = RecipeBook != null ? RecipeBook.IsAvailable(recipe) : !recipe.IsSecret;
            if (!available && !experimentMode) return CookResult.RecipeLocked;

            PendingRecipe = recipe;
            onReadyForQte?.Invoke(recipe);
            return CookResult.ReadyForQte;
        }

        /// <summary>UnityEvent-friendly version for a "Cook" button.</summary>
        public void Cook() => TryCook(out _);

        /// <summary>Called by the QTE when it ends. Empties the utensil either way.</summary>
        public void Complete(bool qteSuccess)
        {
            RecipeData recipe = PendingRecipe;
            PendingRecipe = null;
            if (recipe != null)
            {
                if (qteSuccess)
                {
                    if (recipe.IsSecret && RecipeBook != null && RecipeBook.Unlock(recipe))
                        onSecretRecipeUnlocked?.Invoke(recipe);
                    onDishCooked?.Invoke(recipe.Output);
                }
                else onCookFailed?.Invoke();
            }
            Clear();
        }

        public void Clear()
        {
            if (IsCooking) return;
            placed.Clear();
            RefreshVisual();
        }

        public IEnumerable<string> PlacedIds => placed.Select(i => i.Id);

        private void RefreshVisual()
        {
            if (utensil == null) return;
            Sprite s = utensil.GetSprite(State);
            if (spriteRenderer != null) spriteRenderer.sprite = s;
            if (uiImage != null) uiImage.sprite = s;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (utensil == null) Debug.LogWarning($"[CookingStation] '{name}' has no utensil assigned.", this);
            if (database == null) Debug.LogWarning($"[CookingStation] '{name}' has no GameDatabase assigned.", this);
            if (spriteRenderer == null && uiImage == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }
#endif
    }
}
