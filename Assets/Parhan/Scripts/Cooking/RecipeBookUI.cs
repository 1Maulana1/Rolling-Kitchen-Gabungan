using System;
using System.Linq;
using RollingKitchenParhan.Data;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// Toggleable recipe list (B / Tab or the RESEP button; Esc or TUTUP closes).
    /// Rows are rebuilt from GameDatabase every time the book opens, so new recipes
    /// and newly unlocked secrets appear automatically. Locked secrets show "???".
    /// Does not lock gameplay; optionally pauses customer timers while open.
    /// </summary>
    public class RecipeBookUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PrototypeKitchenState state;
        [SerializeField] private GameDatabase database;
        [SerializeField] private CustomerOrderManager customers;
        [SerializeField] private TimingNeedleQte qte;

        [Header("UI")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform listRoot;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Font font;

        [Header("Input")]
        [Tooltip("Off for a book opened by another menu (the pause menu), which handles the keys itself.")]
        [SerializeField] private bool listenForHotkeys = true;
        [SerializeField] private KeyCode toggleKey = KeyCode.B;
        [SerializeField] private KeyCode altToggleKey = KeyCode.Tab;
        [SerializeField] private KeyCode closeKey = KeyCode.Escape;

        [Header("Rules")]
        [Tooltip("Show the ingredients of secret recipes before they are discovered.")]
        [SerializeField] private bool revealLockedIngredients;
        [Tooltip("Stop customer patience timers while the book is open.")]
        [SerializeField] private bool pauseCustomersWhileOpen = true;
        [SerializeField] private float rowHeight = 84f;

        /// <summary>(message, isError) for the HUD status line.</summary>
        public event Action<string, bool> Message;
        public event Action<bool> VisibilityChanged;

        public bool IsOpen => panel != null && panel.activeSelf;

        private GameDatabase Db => database != null ? database : state != null ? state.Database : null;

        private void Awake()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (openButton != null) openButton.onClick.AddListener(Toggle);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (panel != null) panel.SetActive(false);
        }

        private void OnDisable()
        {
            if (customers != null) customers.Resume(this);
            UIOverlayState.SetOpen(this, false);
        }

        /// <summary>Uses another scene's kitchen state, so discovered secrets show as unlocked.</summary>
        public void BindState(PrototypeKitchenState value)
        {
            if (value != null) state = value;
        }

        private void Update()
        {
            if (!listenForHotkeys || GamePause.IsPaused) return;
            if (ConfirmationModal.AnyOpen || ConfirmationModal.LastClosedFrame == Time.frameCount) return;
            if (ParhanInput.GetKeyDown(toggleKey) || ParhanInput.GetKeyDown(altToggleKey)) Toggle();
            else if (IsOpen && ParhanInput.GetKeyDown(closeKey)) Close();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (panel == null || IsOpen) return;
            if (qte != null && qte.IsRunning)
            {
                Message?.Invoke("Selesaikan QTE dulu sebelum membuka buku resep.", true);
                return;
            }
            Rebuild();
            panel.SetActive(true);
            if (pauseCustomersWhileOpen && customers != null) customers.Pause(this);
            if (listenForHotkeys) UIOverlayState.SetOpen(this, true);
            VisibilityChanged?.Invoke(true);
        }

        public void Close()
        {
            if (panel == null || !IsOpen) return;
            panel.SetActive(false);
            if (customers != null) customers.Resume(this);
            UIOverlayState.SetOpen(this, false);
            VisibilityChanged?.Invoke(false);
        }

        // ---------- Rows ----------

        public void Rebuild()
        {
            if (listRoot == null) return;
            for (int i = listRoot.childCount - 1; i >= 0; i--) Destroy(listRoot.GetChild(i).gameObject);

            var db = Db;
            if (db == null) return;
            RecipeBook book = state != null ? state.RecipeBook : null;
            var ordered = db.Recipes.Where(r => r != null)
                .OrderBy(r => r.UtensilId, StringComparer.Ordinal)
                .ThenBy(r => r.IsSecret)
                .ThenBy(r => r.Output != null ? r.Output.SellPrice : 0);

            float y = 0f;
            foreach (var recipe in ordered)
            {
                bool unlocked = !recipe.IsSecret || (book != null && book.IsUnlocked(recipe.Id));
                BuildRow(recipe, unlocked, y);
                y -= rowHeight + 8f;
            }
            listRoot.sizeDelta = new Vector2(listRoot.sizeDelta.x, -y);
        }

        private void BuildRow(RecipeData recipe, bool unlocked, float y)
        {
            var row = NewRect("Row_" + recipe.Id, listRoot, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1));
            row.anchoredPosition = new Vector2(0, y);
            row.sizeDelta = new Vector2(0, rowHeight);
            var bg = row.gameObject.AddComponent<Image>();
            bg.color = new Color(RKPalette.Cream.r, RKPalette.Cream.g, RKPalette.Cream.b, unlocked ? 0.10f : 0.05f);
            bg.raycastTarget = false;

            // Utensil tag
            bool pan = recipe.UtensilId == GameIds.Utensil.Pan;
            var tag = NewRect("Utensil", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f));
            tag.anchoredPosition = new Vector2(12, 0);
            tag.sizeDelta = new Vector2(84, 40);
            var tagBg = tag.gameObject.AddComponent<SlantedGraphic>();
            tagBg.Slant = 12;
            tagBg.color = pan ? RKPalette.Gold : RKPalette.Tangerine;
            tagBg.raycastTarget = false;
            Label(tag, recipe.Utensil != null ? recipe.Utensil.DisplayName.ToUpperInvariant() : "?", 22, RKPalette.Prussian, TextAnchor.MiddleCenter);

            // Dish icon
            var iconRt = NewRect("DishIcon", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f));
            iconRt.anchoredPosition = new Vector2(110, 0);
            iconRt.sizeDelta = new Vector2(68, 68);
            var icon = iconRt.gameObject.AddComponent<Image>();
            icon.sprite = SpriteCrop.Tight(recipe.Output != null ? recipe.Output.Icon : null);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = icon.sprite != null;
            if (!unlocked) icon.color = new Color(0f, 0f, 0f, 0.85f); // silhouette

            // Name + price / secret state
            string name = unlocked && recipe.Output != null ? recipe.Output.DisplayName.ToUpperInvariant() : "???";
            var nameRt = NewRect("Name", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0));
            nameRt.anchoredPosition = new Vector2(196, 2);
            nameRt.sizeDelta = new Vector2(360, 34);
            Label(nameRt, name, 28, unlocked ? RKPalette.Gold : RKPalette.Cream, TextAnchor.LowerLeft);

            string sub = recipe.IsSecret
                ? (unlocked ? "RAHASIA  |  TERBUKA" : "RAHASIA  |  cari di Eksperimen")
                : $"HARGA {(recipe.Output != null ? recipe.Output.SellPrice : 0)}";
            if (recipe.IsSecret && unlocked && recipe.Output != null) sub += $"  |  HARGA {recipe.Output.SellPrice}";
            var subRt = NewRect("Info", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 1));
            subRt.anchoredPosition = new Vector2(196, -2);
            subRt.sizeDelta = new Vector2(360, 30);
            Label(subRt, sub, 19, recipe.IsSecret && !unlocked ? RKPalette.Tangerine : RKPalette.Cream, TextAnchor.UpperLeft);

            // Ingredient chips
            bool showIngredients = unlocked || revealLockedIngredients;
            var ingredients = recipe.Ingredients.Where(i => i != null).ToList();
            for (int i = 0; i < ingredients.Count; i++)
            {
                var chip = NewRect("Ingredient_" + i, row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f));
                chip.anchoredPosition = new Vector2(640 + i * 104, 0);
                chip.sizeDelta = new Vector2(96, 74);

                var chipIconRt = NewRect("Icon", chip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1));
                chipIconRt.anchoredPosition = new Vector2(0, -2);
                chipIconRt.sizeDelta = new Vector2(44, 44);
                var chipLabelRt = NewRect("Label", chip, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0));
                chipLabelRt.sizeDelta = new Vector2(0, 24);

                if (showIngredients)
                {
                    var img = chipIconRt.gameObject.AddComponent<Image>();
                    img.sprite = SpriteCrop.Tight(ingredients[i].Sprite);
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    Label(chipLabelRt, ingredients[i].DisplayName, 18, RKPalette.Cream, TextAnchor.MiddleCenter);
                }
                else
                {
                    Label(chipIconRt, "?", 36, RKPalette.Tangerine, TextAnchor.MiddleCenter);
                    Label(chipLabelRt, "???", 18, RKPalette.Cream, TextAnchor.MiddleCenter);
                }
            }
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            return rt;
        }

        private Text Label(RectTransform parent, string text, int size, Color color, TextAnchor align)
        {
            var rt = NewRect("Text", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
