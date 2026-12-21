using System.Collections.Generic;
using RollingKitchenParhan.Cooking;
using RollingKitchenParhan.Data;
using RollingKitchenParhan.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Market
{
    /// <summary>
    /// Panel belanja lapak pasar (versi projek ini dari MarketView projek Rolling-Kitchen-2026-12-03).
    /// Tidak perlu dipasang di scene: begitu lapak mana pun dibuka (MarketStall.AnyOpened), panel ini dibuat
    /// sendiri dari kode. Menampilkan dagangan lapak dengan harga hari ini, tren, sisa stok pedagang, diskon,
    /// stok yang dimiliki, dan kapasitas truk. Esc / TUTUP menutup panel dan menyimpan ke slot aktif.
    /// </summary>
    public class MarketShopUI : MonoBehaviour
    {
        private const float RowHeight = 96f;

        private static MarketShopUI instance;

        private Font font;
        private GameObject root;
        private Text titleText;
        private Text discountText;
        private Text infoText;
        private Text descriptionText;
        private Text messageText;
        private RectTransform listRoot;
        private readonly List<Row> rows = new List<Row>();
        private MarketStallData stall;
        private float messageUntil;

        private class Row
        {
            public IngredientData item;
            public Text name;
            public Text price;
            public Text stock;
            public Button buy;
            public Image icon;
        }

        public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            // MarketStall mengosongkan event ini di SubsystemRegistration, jadi daftar ulang tiap Play.
            MarketStall.AnyOpened -= OnAnyStallOpened;
            MarketStall.AnyOpened += OnAnyStallOpened;
        }

        private static void OnAnyStallOpened(MarketStall stall)
        {
            if (stall == null || stall.Data == null) return;
            if (instance == null) instance = new GameObject("Market Shop UI").AddComponent<MarketShopUI>();
            instance.Open(stall.Data);
        }

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            GameplayInputLock.Unlock(this);
            UIOverlayState.SetOpen(this, false);
        }

        // ---------- Buka / tutup ----------

        public void Open(MarketStallData data)
        {
            if (data == null) return;
            stall = data;
            UIGuard.EnsureEventSystem();

            int day = GameEconomy.Day;
            foreach (var item in data.Goods) GameEconomy.Inventory.Register(item);

            titleText.text = data.DisplayName.ToUpperInvariant();
            float disc = MarketPricing.DiscountFor(data, day);
            discountText.text = disc > 0f ? $"DISKON LANGGANAN {disc * 100f:0}% HARI INI!" : "";
            discountText.gameObject.SetActive(disc > 0f);
            descriptionText.text = data.Description;

            BuildRows(MarketPricing.StockFor(data, day));
            ShowMessage("", false, 0f);

            root.SetActive(true);
            GameplayInputLock.Lock(this);
            UIOverlayState.SetOpen(this, true);
            GameSounds.Play(s => s.pickUp);
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            stall = null;
            GameplayInputLock.Unlock(this);
            UIOverlayState.SetOpen(this, false);
            UIGuard.ClearSelection();
            GameSounds.Play(s => s.drop);
            GameEconomy.SaveToActiveSlot();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (messageUntil > 0f && Time.unscaledTime > messageUntil) ShowMessage("", false, 0f);
            if (GamePause.IsPaused) return;
            if (ParhanInput.GetKeyDown(KeyCode.Escape)) Close();
        }

        // ---------- Beli ----------

        private void Buy(IngredientData item)
        {
            switch (MarketPricing.TryBuy(stall, item))
            {
                case MarketPricing.BuyResult.Ok:
                    GameSounds.Play(s => s.coin);
                    ShowMessage($"+1 {item.DisplayName}", false, 1.5f);
                    break;
                case MarketPricing.BuyResult.SoldOut:
                    GameSounds.Play(s => s.wrong);
                    ShowMessage($"{item.DisplayName} sudah habis hari ini.", true, 2.5f);
                    break;
                case MarketPricing.BuyResult.NotEnoughCash:
                    GameSounds.Play(s => s.wrong);
                    ShowMessage("Uang tidak cukup.", true, 2.5f);
                    break;
                case MarketPricing.BuyResult.TruckFull:
                    GameSounds.Play(s => s.wrong);
                    ShowMessage("Truk penuh, tidak bisa membawa bahan lagi.", true, 2.5f);
                    break;
            }
            Refresh();
        }

        private void Refresh()
        {
            if (stall == null) return;
            int day = GameEconomy.Day;
            int cash = GameEconomy.Cash;
            bool full = GameEconomy.StockFull;
            var inv = GameEconomy.Inventory;

            string truck = $"Stok truk {inv.TotalCount}/{GameEconomy.TruckCapacity}";
            if (full) truck = Colored(truck + " (PENUH)", RKPalette.Crimson);
            infoText.text = $"Hari {day}     Uang Rp {cash:N0}     {truck}";

            foreach (var row in rows)
            {
                var item = row.item;
                int basePrice = MarketPricing.GetPrice(item, day);
                int price = MarketPricing.GetSalePrice(stall, item, day);
                int trend = MarketPricing.GetTrend(item, day);
                int vendorStock = MarketPricing.VendorStock(item, day);
                int owned = inv.Get(item);

                row.name.text = owned > 0 ? $"{item.DisplayName}  <size=22>(punya {owned})</size>" : item.DisplayName;

                string arrow = trend > 0 ? Colored(" ▲", RKPalette.Crimson) : trend < 0 ? Colored(" ▼", RKPalette.Tangerine) : "";
                string old = basePrice > price ? $"  <size=20>(dari {basePrice:N0})</size>" : "";
                row.price.text = $"Rp {price:N0}{arrow}{old}";

                row.stock.text = vendorStock <= 0 ? Colored("Habis", RKPalette.Crimson)
                               : vendorStock <= 3 ? Colored($"Sisa {vendorStock}", RKPalette.Tangerine)
                               : $"Sisa {vendorStock}";

                row.buy.interactable = vendorStock > 0 && cash >= price && !full;
                float a = vendorStock > 0 ? 1f : 0.45f;
                row.icon.color = new Color(1f, 1f, 1f, a);
                row.name.color = WithAlpha(RKPalette.Prussian, a);
                row.price.color = WithAlpha(RKPalette.Prussian, a);
            }
        }

        private void ShowMessage(string text, bool error, float seconds)
        {
            messageText.text = text;
            messageText.color = error ? RKPalette.Crimson : RKPalette.Gold;
            messageUntil = seconds > 0f ? Time.unscaledTime + seconds : 0f;
        }

        // ---------- Tampilan (dibuat dari kode) ----------

        private void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            root = canvasGo;

            // Latar gelap seluruh layar (juga menahan klik ke dunia di belakang).
            var backdrop = NewRect("Backdrop", canvasGo.transform, Vector2.zero, Vector2.one);
            backdrop.gameObject.AddComponent<Image>().color = RKPalette.Backdrop(0.6f);

            // Panel utama.
            var panel = NewRect("Panel", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            panel.sizeDelta = new Vector2(980, 760);
            panel.gameObject.AddComponent<Image>().color = RKPalette.Prussian;
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = RKPalette.Gold;
            outline.effectDistance = new Vector2(5, -5);
            panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.AddComponent<UIPopAnimator>();

            // Judul di pita emas.
            var header = NewRect("Header", panel, new Vector2(0, 1), new Vector2(1, 1));
            header.pivot = new Vector2(0.5f, 1);
            header.sizeDelta = new Vector2(0, 84);
            header.gameObject.AddComponent<Image>().color = RKPalette.Gold;
            titleText = Label(header, "Title", 40, RKPalette.Prussian, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(titleText.rectTransform, 24, 0);

            discountText = Label(panel, "Discount", 26, RKPalette.Tangerine, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(discountText.rectTransform, -98, 34);

            infoText = Label(panel, "Info", 26, RKPalette.Cream, TextAnchor.MiddleCenter);
            Place(infoText.rectTransform, -136, 34);

            descriptionText = Label(panel, "Description", 22, RKPalette.Cream, TextAnchor.MiddleCenter, FontStyle.Italic);
            Place(descriptionText.rectTransform, -172, 30);

            // Daftar dagangan.
            listRoot = NewRect("Goods", panel, new Vector2(0, 1), new Vector2(1, 1));
            listRoot.pivot = new Vector2(0.5f, 1);
            listRoot.anchoredPosition = new Vector2(0, -214);
            listRoot.sizeDelta = new Vector2(-64, 420);
            var layout = listRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            messageText = Label(panel, "Message", 26, RKPalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            var mr = messageText.rectTransform;
            mr.anchorMin = new Vector2(0, 0);
            mr.anchorMax = new Vector2(1, 0);
            mr.pivot = new Vector2(0.5f, 0);
            mr.anchoredPosition = new Vector2(0, 104);
            mr.sizeDelta = new Vector2(-64, 34);

            var close = MakeButton(panel, "Close", "TUTUP  [Esc]", RKPalette.Cream, new Vector2(300, 64));
            var cr = (RectTransform)close.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0);
            cr.pivot = new Vector2(0.5f, 0);
            cr.anchoredPosition = new Vector2(0, 28);
            close.onClick.AddListener(Close);
        }

        private void BuildRows(List<IngredientData> goods)
        {
            rows.Clear();
            for (int i = listRoot.childCount - 1; i >= 0; i--)
            {
                var old = listRoot.GetChild(i);
                old.SetParent(null, false); // keluar dari layout sekarang; Destroy baru terjadi di akhir frame
                Destroy(old.gameObject);
            }

            if (goods.Count == 0)
            {
                var empty = Label(listRoot, "Empty", 28, RKPalette.Cream, TextAnchor.MiddleCenter, FontStyle.Italic);
                empty.text = "Belum ada barang yang dijual di lapak ini.";
                empty.rectTransform.sizeDelta = new Vector2(0, RowHeight);
                return;
            }

            foreach (var item in goods)
            {
                var rowRect = NewRect("Row_" + item.Id, listRoot, new Vector2(0, 1), new Vector2(1, 1));
                rowRect.sizeDelta = new Vector2(0, RowHeight);
                rowRect.gameObject.AddComponent<Image>().color = RKPalette.Cream;

                var row = new Row { item = item };

                var iconRect = NewRect("Icon", rowRect, new Vector2(0, 0.5f), new Vector2(0, 0.5f));
                iconRect.anchoredPosition = new Vector2(56, 0);
                iconRect.sizeDelta = new Vector2(76, 76);
                row.icon = iconRect.gameObject.AddComponent<Image>();
                row.icon.sprite = SpriteCrop.Tight(item.Sprite);
                row.icon.preserveAspect = true;
                row.icon.enabled = row.icon.sprite != null;

                row.name = Label(rowRect, "Name", 30, RKPalette.Prussian, TextAnchor.MiddleLeft, FontStyle.Bold);
                Span(row.name.rectTransform, 108, 380);

                row.price = Label(rowRect, "Price", 28, RKPalette.Prussian, TextAnchor.MiddleLeft);
                Span(row.price.rectTransform, 492, 230);

                row.stock = Label(rowRect, "Stock", 24, RKPalette.Prussian, TextAnchor.MiddleLeft);
                Span(row.stock.rectTransform, 724, 110);

                row.buy = MakeButton(rowRect, "Buy", "BELI", RKPalette.Gold, new Vector2(110, 64));
                var br = (RectTransform)row.buy.transform;
                br.anchorMin = br.anchorMax = new Vector2(1, 0.5f);
                br.pivot = new Vector2(1, 0.5f);
                br.anchoredPosition = new Vector2(-16, 0);
                var captured = item;
                row.buy.onClick.AddListener(() => Buy(captured));

                rows.Add(row);
            }
        }

        private Button MakeButton(Transform parent, string name, string caption, Color color, Vector2 size)
        {
            var rect = NewRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            rect.sizeDelta = size;
            var img = rect.gameObject.AddComponent<Image>();
            img.color = color;
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = RKPalette.Prussian;
            shadow.effectDistance = new Vector2(4, -4);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = RKPalette.Tangerine;
            colors.selectedColor = color;
            colors.pressedColor = RKPalette.Tangerine;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            button.colors = colors;
            rect.gameObject.AddComponent<UiHoverSound>();

            var label = Label(rect, "Label", 26, RKPalette.Prussian, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.text = caption;
            Stretch(label.rectTransform, 0, 0);
            return button;
        }

        private Text Label(Transform parent, string name, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            var rect = NewRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var t = rect.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private static void Stretch(RectTransform r, float padX, float padY)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(padX, padY);
            r.offsetMax = new Vector2(-padX, -padY);
        }

        /// <summary>Baris penuh lebar panel pada jarak y dari atas.</summary>
        private static void Place(RectTransform r, float y, float height)
        {
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = new Vector2(1, 1);
            r.pivot = new Vector2(0.5f, 1);
            r.anchoredPosition = new Vector2(0, y);
            r.sizeDelta = new Vector2(-64, height);
        }

        /// <summary>Kolom di baris: mulai x dari kiri, selebar width, setinggi baris.</summary>
        private static void Span(RectTransform r, float x, float width)
        {
            r.anchorMin = new Vector2(0, 0);
            r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 0.5f);
            r.anchoredPosition = new Vector2(x, 0);
            r.sizeDelta = new Vector2(width, 0);
        }

        private static string Colored(string text, Color c) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{text}</color>";

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
