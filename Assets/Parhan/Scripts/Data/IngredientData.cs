using UnityEngine;

namespace RollingKitchenParhan.Data
{
    [CreateAssetMenu(menuName = "Rolling Kitchen (Parhan)/Ingredient", fileName = "ING_New", order = 0)]
    public class IngredientData : GameDataAsset
    {
        /// <summary>Tint used when an ingredient has no dimmed sprite yet.</summary>
        public static readonly Color FallbackDimTint = new Color(0.4f, 0.4f, 0.45f, 1f);

        [Header("Sprites (Assets/Sprite/Enviorement/Props/Masakan/Bahan-Bahan)")]
        [SerializeField] private Sprite sprite;
        [Tooltip("Optional dimmed version shown when stock is 0. If empty, the normal sprite is tinted instead.")]
        [SerializeField] private Sprite outOfStockSprite;

        [Header("Economy")]
        [Tooltip("Market price before the daily fluctuation is applied.")]
        [SerializeField, Min(0)] private int basePrice = 5;
        [Tooltip("Berapa hari bahan bisa dipakai, termasuk hari beli. 0 = tidak pernah basi.")]
        [SerializeField, Min(0)] private int shelfLifeDays;

        public override GameIdCategory Category => GameIdCategory.Ingredient;
        public Sprite Sprite => sprite;
        public Sprite OutOfStockSprite => outOfStockSprite;
        public int BasePrice => basePrice;
        /// <summary>Umur pakai dalam hari (0 = tidak basi). Dibeli hari d, masih bisa dipakai sampai hari d + umur - 1.</summary>
        public int ShelfLifeDays => shelfLifeDays;

        public Sprite GetSprite(bool inStock)
        {
            return inStock || outOfStockSprite == null ? sprite : outOfStockSprite;
        }

        /// <summary>White normally; a grey tint only when out of stock and no dimmed sprite exists.</summary>
        public Color GetTint(bool inStock)
        {
            return inStock || outOfStockSprite != null ? Color.white : FallbackDimTint;
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (sprite == null) Warn("has no sprite assigned.");
        }
#endif
    }
}
