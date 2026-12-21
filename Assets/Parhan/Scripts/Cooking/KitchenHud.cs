using System.Collections.Generic;
using System.Linq;
using RollingKitchenParhan.Data;
using RollingKitchenParhan.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// Prototype HUD for Inside-FoodTruck. Connects the fridge drag, the Pan/Pot
    /// stations, the timing QTE and the dish result popup:
    /// drag ingredients → Cook (button, C key or click the utensil) → QTE →
    /// result → Serve (adds cash, empties the utensil).
    /// </summary>
    public class KitchenHud : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private PrototypeKitchenState state;
        [SerializeField] private IngredientDragController dragController;
        [SerializeField] private TimingNeedleQte qte;
        [SerializeField] private List<CookingStation> stations = new List<CookingStation>();
        [SerializeField] private Camera worldCamera;

        [Header("Cash")]
        [SerializeField] private Text cashText;
        [SerializeField] private Text cashDeltaText;

        [Header("Status line")]
        [SerializeField] private Text statusText;
        [SerializeField] private CanvasGroup statusGroup;
        [SerializeField] private Graphic statusBackground;
        [SerializeField] private float statusSeconds = 2.5f;

        [Header("Station panel")]
        [SerializeField] private Text stationText;
        [SerializeField] private Button cookButton;
        [SerializeField] private Button discardButton;
        [SerializeField] private KeyCode cookKey = KeyCode.C;
        [SerializeField] private KeyCode discardKey = KeyCode.X;

        [Header("Mode (Service / Experiment)")]
        [SerializeField] private Button modeButton;
        [SerializeField] private Text modeLabel;
        [SerializeField] private KeyCode modeKey = KeyCode.M;
        [Tooltip("Start in Experiment mode (home kitchen).")]
        [SerializeField] private bool startInExperimentMode;
        [Tooltip("Off: the mode is fixed (the Mode button and key do nothing).")]
        [SerializeField] private bool allowModeSwitch = true;
        [Tooltip("Off: finished dishes earn no cash (home kitchen practice).")]
        [SerializeField] private bool sellDishes = true;

        [Header("Ingredient tooltip")]
        [SerializeField] private RectTransform tooltip;
        [SerializeField] private Text tooltipText;
        [SerializeField] private Vector2 tooltipOffset = new Vector2(24f, 24f);

        [Header("Dish result popup")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Image dishIcon;
        [SerializeField] private Text dishNameText;
        [SerializeField] private Text dishPriceText;
        [SerializeField] private Text unlockText;
        [SerializeField] private Button serveButton;
        [SerializeField] private KeyCode serveKey = KeyCode.Return;
        [SerializeField] private int tipPerPerfect = 2;

        [Header("Customers")]
        [SerializeField] private CustomerOrderManager customers;
        [Tooltip("Result popup line saying which customer gets the dish.")]
        [SerializeField] private Text serveTargetText;
        [Tooltip("Price % paid when nobody is waiting for the finished dish (0 = it is wasted).")]
        [SerializeField, Range(0, 100)] private int unmatchedSalePercent = 50;

        [Header("Recipe book")]
        [SerializeField] private RecipeBookUI recipeBook;

        [Header("Prototype")]
        [SerializeField] private KeyCode restockKey = KeyCode.R;

        private CookingStation selected;
        private CookingStation cookingStation;
        private RecipeData cookingRecipe;
        private QteResult lastResult;
        private FridgeIngredient hovered;
        private bool busy;
        private bool resultOpen;
        private bool experimentMode;
        private float statusTimer;
        private float deltaTimer;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            foreach (var s in stations.Where(s => s != null))
            {
                var station = s;
                if (state != null) station.RecipeBook = state.RecipeBook;
                station.onReadyForQte.AddListener(r => BeginQte(station, r));
                station.onIngredientAdded.AddListener(_ => { Select(station); });
            }
            if (cookButton != null) cookButton.onClick.AddListener(CookSelected);
            if (discardButton != null) discardButton.onClick.AddListener(DiscardSelected);
            if (modeButton != null) modeButton.onClick.AddListener(ToggleMode);
            if (serveButton != null) serveButton.onClick.AddListener(Serve);
            if (resultPanel != null) resultPanel.SetActive(false);
            if (tooltip != null) tooltip.gameObject.SetActive(false);
            if (statusGroup != null) statusGroup.alpha = 0f;
            if (cashDeltaText != null) cashDeltaText.text = "";
        }

        private void OnEnable()
        {
            if (dragController != null)
            {
                dragController.Message += ShowStatus;
                dragController.StationClicked += RequestCook;
                dragController.HoverChanged += OnHover;
                dragController.IngredientAdded += OnIngredientAdded;
            }
            if (state != null)
            {
                state.Changed += RefreshAll;
                state.CashChanged += OnCashChanged;
            }
            if (customers != null)
            {
                customers.CustomerArrived += OnCustomerArrived;
                customers.CustomerLeft += OnCustomerLeft;
                customers.CustomerClicked += OnCustomerClicked;
            }
            if (recipeBook != null) recipeBook.Message += ShowStatus;
        }

        private void OnDisable()
        {
            if (dragController != null)
            {
                dragController.Message -= ShowStatus;
                dragController.StationClicked -= RequestCook;
                dragController.HoverChanged -= OnHover;
                dragController.IngredientAdded -= OnIngredientAdded;
            }
            if (state != null)
            {
                state.Changed -= RefreshAll;
                state.CashChanged -= OnCashChanged;
            }
            if (customers != null)
            {
                customers.CustomerArrived -= OnCustomerArrived;
                customers.CustomerLeft -= OnCustomerLeft;
                customers.CustomerClicked -= OnCustomerClicked;
            }
            if (recipeBook != null) recipeBook.Message -= ShowStatus;
            GameplayInputLock.Unlock(this);
            GameSounds.StopLoop();
        }

        private void Start()
        {
            selected = stations.FirstOrDefault(s => s != null);
            SetMode(startInExperimentMode);
            if (modeButton != null && !allowModeSwitch) modeButton.gameObject.SetActive(false);
            RefreshAll();
        }

        private void Update()
        {
            if (!ConfirmationModal.AnyOpen && !GamePause.IsPaused) HandleKeys();

            if (statusGroup != null && statusTimer > 0f)
            {
                statusTimer -= Time.unscaledDeltaTime;
                statusGroup.alpha = Mathf.Clamp01(statusTimer / 0.3f);
            }
            if (cashDeltaText != null && deltaTimer > 0f)
            {
                deltaTimer -= Time.unscaledDeltaTime;
                var c = cashDeltaText.color; c.a = Mathf.Clamp01(deltaTimer / 0.4f); cashDeltaText.color = c;
            }
            if (tooltip != null && tooltip.gameObject.activeSelf) MoveTooltip();
        }

        private void HandleKeys()
        {
            if (recipeBook != null && recipeBook.IsOpen) return; // the book owns the keyboard while open
            if (resultOpen)
            {
                if (ParhanInput.GetKeyDown(serveKey) || ParhanInput.GetKeyDown(KeyCode.KeypadEnter)) Serve();
                return;
            }
            if (busy) return;
            if (ParhanInput.GetKeyDown(cookKey)) CookSelected();
            else if (ParhanInput.GetKeyDown(discardKey)) DiscardSelected();
            else if (ParhanInput.GetKeyDown(modeKey)) ToggleMode();
            else if (ParhanInput.GetKeyDown(restockKey) && state != null)
            {
                state.Restock();
                ShowStatus("Stok bahan diisi ulang (prototype).", false);
            }
        }

        // ---------- Cooking flow ----------

        public void CookSelected() => RequestCook(selected);

        public void RequestCook(CookingStation station)
        {
            if (busy || resultOpen || station == null) return;
            Select(station);
            string tool = ToolName(station);
            switch (station.TryCook(out RecipeData recipe))
            {
                case CookResult.NoIngredients:
                    ShowStatus($"{tool} masih kosong. Seret bahan dari kulkas.", true);
                    GameSounds.Play(s => s.wrong);
                    station.GetComponent<StationFeedback>()?.Reject();
                    break;
                case CookResult.NoMatchingRecipe:
                    ShowStatus($"Kombinasi ini bukan resep di {tool}. Buang [{discardKey}] lalu coba lagi.", true);
                    GameSounds.Play(s => s.wrong);
                    station.GetComponent<StationFeedback>()?.Reject();
                    break;
                case CookResult.RecipeLocked:
                    ShowStatus("Resep rahasia terkunci! Temukan dulu di mode Eksperimen.", true);
                    GameSounds.Play(s => s.wrong);
                    station.GetComponent<StationFeedback>()?.Reject();
                    break;
                case CookResult.NoUtensil:
                    ShowStatus("Station belum diatur (utensil/database kosong).", true);
                    break;
                // ReadyForQte: BeginQte already ran via onReadyForQte.
            }
        }

        private void BeginQte(CookingStation station, RecipeData recipe)
        {
            busy = true;
            cookingStation = station;
            cookingRecipe = recipe;
            GameplayInputLock.Lock(this);
            if (customers != null) customers.SetCooking(true);
            SetTooltip(null);
            RefreshButtons();

            bool discovering = recipe.IsSecret && state != null && !state.RecipeBook.IsUnlocked(recipe.Id);
            string title = discovering ? "EKSPERIMEN!" : recipe.Output != null ? recipe.Output.DisplayName.ToUpperInvariant() : "MASAK!";
            StartCookingSound(station);
            if (qte != null) qte.Begin(title, recipe.QteDifficulty, station.transform.position, worldCamera, OnQteDone);
            else OnQteDone(new QteResult { Success = true });
        }

        private void OnQteDone(QteResult result)
        {
            lastResult = result;
            GameSounds.StopLoop();
            if (result.Success && cookingRecipe != null && cookingRecipe.Output != null)
            {
                ShowResult();
                return;
            }
            cookingStation.Complete(false);
            ShowStatus("Gosong! Bahan terbuang. Coba lagi.", true);
            EndCooking();
        }

        private void ShowResult()
        {
            DishData dish = cookingRecipe.Output;
            int tip = lastResult.Perfect * tipPerPerfect;
            bool newSecret = cookingRecipe.IsSecret && state != null && !state.RecipeBook.IsUnlocked(cookingRecipe.Id);

            if (dishIcon != null) { dishIcon.sprite = dish.Icon; dishIcon.enabled = dish.Icon != null; dishIcon.preserveAspect = true; }
            if (dishNameText != null) dishNameText.text = dish.DisplayName.ToUpperInvariant();
            if (dishPriceText != null)
                dishPriceText.text = tip > 0 ? $"HARGA {dish.SellPrice}  +  TIP {tip}  =  {dish.SellPrice + tip}" : $"HARGA {dish.SellPrice}";
            if (unlockText != null)
            {
                unlockText.gameObject.SetActive(newSecret);
                unlockText.text = "RESEP RAHASIA DITEMUKAN!";
            }
            if (serveTargetText != null) serveTargetText.text = ServeTargetLine(dish);
            resultOpen = true;
            if (resultPanel != null) resultPanel.SetActive(true);
            GameSounds.Play(s => s.dishReady);
        }

        /// <summary>SAJIKAN button / Enter: gives the dish to the waiting customer who ordered it (least time left).</summary>
        public void Serve()
        {
            if (!resultOpen || cookingRecipe == null) return;
            ServeTo(customers != null ? customers.FindBestMatch(cookingRecipe.Output) : null);
        }

        /// <summary>
        /// Finishes the cooked dish. With a customer: full price + PERFECT tips + patience tip.
        /// Without one (nobody ordered it, or no customer system): sold at unmatchedSalePercent.
        /// </summary>
        public void ServeTo(Customer customer)
        {
            if (!resultOpen || cookingRecipe == null) return;
            DishData dish = cookingRecipe.Output;
            int perfectTip = lastResult.Perfect * tipPerPerfect;

            int earned;
            string message;
            bool hasCustomerSystem = customers != null;
            if (!sellDishes)
            {
                earned = 0;
                message = $"{dish.DisplayName} berhasil dimasak!";
            }
            else if (customer != null && hasCustomerSystem && customers.IsWaiting(customer))
            {
                int patienceTip = customers.PatienceTip(customer);
                earned = dish.SellPrice + perfectTip + patienceTip;
                customers.Serve(customer);
                message = $"Pelanggan #{customer.Number} senang dapat {dish.DisplayName}! +{earned}";
            }
            else if (!hasCustomerSystem)
            {
                earned = dish.SellPrice + perfectTip;
                message = $"{dish.DisplayName} disajikan! +{earned}";
            }
            else
            {
                earned = Mathf.RoundToInt(dish.SellPrice * unmatchedSalePercent / 100f);
                message = earned > 0
                    ? $"Tidak ada yang pesan {dish.DisplayName}. Dijual murah +{earned}"
                    : $"Tidak ada yang pesan {dish.DisplayName}. Masakan terbuang.";
            }

            cookingStation.Complete(true);           // unlocks secret, raises onDishCooked, empties utensil
            if (state != null && earned > 0) state.AddCash(earned);

            resultOpen = false;
            if (resultPanel != null) resultPanel.SetActive(false);
            ShowStatus(message, false);
            EndCooking();
        }

        private string ServeTargetLine(DishData dish)
        {
            if (customers == null) return "";
            Customer target = customers.FindBestMatch(dish);
            if (target != null)
                return $"UNTUK PELANGGAN #{target.Number}  (+TIP CEPAT {customers.PatienceTip(target)})";
            return unmatchedSalePercent > 0
                ? $"TIDAK ADA YANG PESAN  -  DIJUAL {unmatchedSalePercent}%"
                : "TIDAK ADA YANG PESAN  -  MASAKAN TERBUANG";
        }

        // ---------- Customers ----------

        private void OnCustomerArrived(Customer c)
        {
            if (!busy && !resultOpen) ShowStatus($"Pelanggan #{c.Number} pesan {c.Dish.DisplayName}!", false);
        }

        private void OnCustomerLeft(Customer c, CustomerLeaveReason reason)
        {
            if (reason == CustomerLeaveReason.TimedOut)
                ShowStatus($"Pelanggan #{c.Number} pergi, kelamaan menunggu {c.Dish.DisplayName}!", true);
            if (resultOpen && serveTargetText != null && cookingRecipe != null)
                serveTargetText.text = ServeTargetLine(cookingRecipe.Output);
        }

        private void OnCustomerClicked(Customer c)
        {
            if (c == null) return;
            if (resultOpen && cookingRecipe != null)
            {
                if (c.Dish == cookingRecipe.Output) ServeTo(c);
                else
                {
                    ShowStatus($"Pelanggan #{c.Number} pesan {c.Dish.DisplayName}, bukan {cookingRecipe.Output.DisplayName}.", true);
                    GameSounds.Play(s => s.wrong);
                }
                return;
            }
            ShowStatus($"Pelanggan #{c.Number} pesan {c.Dish.DisplayName}. Sisa {Mathf.CeilToInt(c.Remaining)} detik.", false);
        }

        /// <summary>Pan sizzles (Menggoreng), Pot boils (Rebus) while the QTE runs.</summary>
        private static void StartCookingSound(CookingStation station)
        {
            bool pot = station.Utensil != null && station.Utensil.Id == GameIds.Utensil.Pot;
            if (pot) GameSounds.StartLoop(s => s.boiling);
            else GameSounds.StartLoop(s => s.frying);
        }

        private void EndCooking()
        {
            GameSounds.StopLoop();
            if (customers != null) customers.SetCooking(false);
            busy = false;
            cookingStation = null;
            cookingRecipe = null;
            GameplayInputLock.Unlock(this);
            RefreshAll();
        }

        public void DiscardSelected()
        {
            if (busy || selected == null) return;
            if (selected.Placed.Count == 0) { ShowStatus($"{ToolName(selected)} sudah kosong.", false); return; }
            selected.Clear();
            ShowStatus($"Isi {ToolName(selected)} dibuang.", true);
            RefreshAll();
        }

        public void ToggleMode() { if (!busy && allowModeSwitch) SetMode(!experimentMode); }

        private void SetMode(bool experiment)
        {
            experimentMode = experiment;
            foreach (var s in stations) if (s != null) s.ExperimentMode = experiment;
            if (customers != null) customers.SetExperimentMode(experiment);
            if (modeLabel != null) modeLabel.text = experiment ? $"MODE: EKSPERIMEN  [{modeKey}]" : $"MODE: SERVIS  [{modeKey}]";
        }

        // ---------- Events ----------

        private void OnIngredientAdded(CookingStation station, IngredientData ingredient)
        {
            Select(station);
        }

        private void OnHover(FridgeIngredient item)
        {
            hovered = item;
            SetTooltip(item);
        }

        private void OnCashChanged(int delta)
        {
            if (delta > 0) GameSounds.Play(s => s.coin);
            if (cashDeltaText == null) return;
            cashDeltaText.text = delta > 0 ? "+" + delta : delta.ToString();
            cashDeltaText.color = delta > 0 ? RKPalette.Gold : RKPalette.Crimson;
            deltaTimer = 1.6f;
        }

        // ---------- View ----------

        private void Select(CookingStation station)
        {
            if (station == null) return;
            selected = station;
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (cashText != null)
            {
                // Shared mode: same source and format as TopStatusHud (GameEconomy.Cash).
                int cash = state == null || state.UsesSharedEconomy ? GameEconomy.Cash : state.Cash;
                cashText.text = $"Rp {cash:N0}";
            }
            if (stationText != null && selected != null)
            {
                int max = selected.Utensil != null ? selected.Utensil.MaxIngredients : RecipeData.MaxIngredients;
                string contents = selected.Placed.Count == 0
                    ? "kosong"
                    : string.Join(" + ", selected.Placed.Select(i => i.DisplayName));
                stationText.text = $"{ToolName(selected).ToUpperInvariant()} ({selected.Placed.Count}/{max}):  {contents}";
            }
            if (hovered != null) SetTooltip(hovered);
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            bool idle = !busy && !resultOpen && selected != null;
            if (cookButton != null) cookButton.interactable = idle && selected.Placed.Count > 0;
            if (discardButton != null) discardButton.interactable = idle && selected.Placed.Count > 0;
            if (modeButton != null) modeButton.interactable = !busy && !resultOpen;
        }

        private void SetTooltip(FridgeIngredient item)
        {
            if (tooltip == null) return;
            bool show = item != null && item.Ingredient != null && !busy;
            tooltip.gameObject.SetActive(show);
            if (!show || tooltipText == null) return;
            int n = state != null ? state.GetStock(item.Ingredient) : 0;
            tooltipText.text = n > 0 ? $"{item.Ingredient.DisplayName}  x{n}" : $"{item.Ingredient.DisplayName}  HABIS";
            MoveTooltip();
        }

        private void MoveTooltip()
        {
            var parent = tooltip.parent as RectTransform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, ParhanInput.mousePosition, null, out Vector2 local))
                tooltip.localPosition = local + tooltipOffset;
        }

        private void ShowStatus(string message, bool isError)
        {
            if (statusText == null) return;
            statusText.text = message;
            statusText.color = isError ? RKPalette.Cream : RKPalette.Prussian;
            if (statusBackground != null) statusBackground.color = isError ? RKPalette.Crimson : RKPalette.Gold;
            statusTimer = statusSeconds;
            if (statusGroup != null) statusGroup.alpha = 1f;
        }

        private static string ToolName(CookingStation s) => s.Utensil != null ? s.Utensil.DisplayName : s.name;
    }
}
