using System;
using System.Collections.Generic;
using UnityEngine;

namespace RollingKitchenParhan.Data
{
    /// <summary>
    /// Which secret recipes the player has discovered. Plain serializable class so the
    /// save system can store it with JsonUtility. Regular recipes are always available.
    /// </summary>
    [Serializable]
    public class RecipeBook
    {
        [SerializeField] private List<string> unlockedRecipeIds = new List<string>();

        public event Action<RecipeData> RecipeUnlocked;

        public IReadOnlyList<string> UnlockedRecipeIds => unlockedRecipeIds;

        public bool IsUnlocked(string recipeId) => unlockedRecipeIds.Contains(recipeId);

        /// <summary>True for regular recipes, and for secret recipes once discovered.</summary>
        public bool IsAvailable(RecipeData recipe)
        {
            return recipe != null && (!recipe.IsSecret || IsUnlocked(recipe.Id));
        }

        /// <summary>Returns true only the first time a secret recipe is unlocked.</summary>
        public bool Unlock(RecipeData recipe)
        {
            if (recipe == null || !recipe.IsSecret || IsUnlocked(recipe.Id)) return false;
            unlockedRecipeIds.Add(recipe.Id);
            RecipeUnlocked?.Invoke(recipe);
            return true;
        }
    }
}
