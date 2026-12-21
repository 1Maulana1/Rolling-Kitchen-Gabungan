using System.Collections.Generic;
using UnityEngine;

namespace RollingKitchenParhan.Data
{
    public enum StallCategory { ProduceEggRice, PoultryMeat, Seafood, SpicesSambalSantan, Specialty }

    /// <summary>
    /// One market stall: look, shop info and collision areas. All areas are in world units
    /// relative to the stall's bottom-centre (its pivot), at scale 1.
    /// </summary>
    [CreateAssetMenu(menuName = "Rolling Kitchen (Parhan)/Market Stall", fileName = "STALL_New", order = 4)]
    public class MarketStallData : GameDataAsset
    {
        [Header("Look (Assets/Sprite/Enviorement/Props/Market-Stalls)")]
        [SerializeField] private Sprite sprite;

        [Header("Shop")]
        [SerializeField] private StallCategory category;
        [SerializeField] private List<IngredientData> goods = new List<IngredientData>();
        [SerializeField] private string interactPrompt = "[E] Belanja";
        [SerializeField, TextArea(2, 4)] private string description;

        [Header("Solid base (blocks the Player)")]
        [SerializeField] private Rect footprint = new Rect(-3.7f, 0f, 7.4f, 2.4f);

        [Header("Interaction zone (trigger in front of the counter)")]
        [SerializeField] private Rect interactArea = new Rect(-3.2f, -2.2f, 6.4f, 3.2f);

        [Header("Prompt")]
        [SerializeField] private Vector2 promptOffset = new Vector2(0f, 8f);

        public override GameIdCategory Category => GameIdCategory.Stall;
        public Sprite Sprite => sprite;
        public StallCategory ShopCategory => category;
        public IReadOnlyList<IngredientData> Goods => goods;
        public string InteractPrompt => interactPrompt;
        public string Description => description;
        public Rect Footprint => footprint;
        public Rect InteractArea => interactArea;
        public Vector2 PromptOffset => promptOffset;

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            if (sprite == null) Warn("has no sprite assigned.");
            if (footprint.width <= 0f || footprint.height <= 0f) Warn("has an empty Footprint, so it will not block the Player.");
            if (interactArea.width <= 0f || interactArea.height <= 0f) Warn("has an empty Interact Area.");
            if (interactArea.yMin >= footprint.yMin) Warn("Interact Area does not reach in front of the Footprint, so the Player cannot trigger it.");
        }
#endif
    }
}
