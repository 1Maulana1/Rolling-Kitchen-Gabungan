using RollingKitchenParhan.Data;
using UnityEngine;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// One draggable ingredient in the fridge. The root sits on the ingredient's
    /// visible pixels (so the collider and drag ghost centre on it); the child
    /// "Visual" holds the full-frame layer sprite. The drag logic lives in
    /// IngredientDragController.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FridgeIngredient : MonoBehaviour
    {
        [SerializeField] private IngredientData ingredient;
        [SerializeField] private SpriteRenderer visual;

        private bool inStock = true;
        private bool picked;
        private float pickedAlpha = 0.35f;

        public IngredientData Ingredient => ingredient;
        public SpriteRenderer Visual => visual;
        public bool InStock => inStock;

        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            Apply();
        }

        public void RefreshStock(bool value)
        {
            inStock = value;
            Apply();
        }

        /// <summary>Fades the fridge copy while its ghost is being dragged.</summary>
        public void SetPicked(bool value, float alpha = 0.35f)
        {
            picked = value;
            pickedAlpha = alpha;
            Apply();
        }

        private void Apply()
        {
            if (visual == null || ingredient == null) return;
            visual.sprite = ingredient.GetSprite(inStock);
            Color c = ingredient.GetTint(inStock);
            if (picked) c.a *= pickedAlpha;
            visual.color = c;
        }

        /// <summary>Builds a copy of the visual whose root is the ingredient centre.</summary>
        public Transform CreateGhost(int sortingOrder)
        {
            var root = new GameObject("DragGhost_" + (ingredient != null ? ingredient.Id : name)).transform;
            root.position = transform.position;

            var child = new GameObject("Visual").transform;
            child.SetParent(root, false);
            child.localPosition = visual.transform.localPosition;
            child.localScale = visual.transform.localScale;

            var sr = child.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = ingredient != null ? ingredient.Sprite : visual.sprite;
            sr.sortingLayerID = visual.sortingLayerID;
            sr.sortingOrder = sortingOrder;
            return root;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (ingredient == null) Debug.LogWarning($"[FridgeIngredient] '{name}' has no IngredientData.", this);
        }
#endif
    }
}
