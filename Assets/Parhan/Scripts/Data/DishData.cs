using UnityEngine;

namespace RollingKitchenParhan.Data
{
    /// <summary>
    /// A finished, sellable dish. Kept separate from RecipeData so prices, icons
    /// and sales statistics don't depend on how the dish is cooked.
    /// </summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen (Parhan)/Dish", fileName = "DISH_New", order = 2)]
    public class DishData : GameDataAsset
    {
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0)] private int sellPrice = 20;
        [SerializeField, TextArea(2, 4)] private string description;

        public override GameIdCategory Category => GameIdCategory.Dish;
        public Sprite Icon => icon;
        public int SellPrice => sellPrice;
        public string Description => description;

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (icon == null) Warn("has no icon assigned.");
        }
#endif
    }
}
