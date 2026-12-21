using UnityEngine;

namespace RollingKitchenParhan.Data
{
    /// <summary>Visual/occupancy state of a utensil. Not part of its ID.</summary>
    public enum UtensilState { Empty, Full }

    /// <summary>
    /// One asset per utensil (TOOL_PAN, TOOL_POT). Recipes check the ID only;
    /// the Empty/Full sprites are just visuals for the station.
    /// </summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen (Parhan)/Cooking Utensil", fileName = "TOOL_New", order = 1)]
    public class CookingUtensilData : GameDataAsset
    {
        [Header("Sprites (Assets/Sprite/Enviorement/Props/Masakan)")]
        [SerializeField] private Sprite emptySprite;
        [SerializeField] private Sprite fullSprite;

        [Header("Rules")]
        [SerializeField, Range(1, RecipeData.MaxIngredients)] private int maxIngredients = RecipeData.MaxIngredients;

        public override GameIdCategory Category => GameIdCategory.Utensil;
        public Sprite EmptySprite => emptySprite;
        public Sprite FullSprite => fullSprite;
        public int MaxIngredients => maxIngredients;

        public Sprite GetSprite(UtensilState state)
        {
            return state == UtensilState.Full && fullSprite != null ? fullSprite : emptySprite;
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (emptySprite == null) Warn("has no Empty sprite assigned.");
            if (fullSprite == null) Warn("has no Full sprite assigned.");
        }
#endif
    }
}
