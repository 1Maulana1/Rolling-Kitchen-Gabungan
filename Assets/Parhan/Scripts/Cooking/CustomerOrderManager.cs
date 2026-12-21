using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RollingKitchenParhan.Data;
using UnityEngine;

namespace RollingKitchenParhan.Cooking
{
    public enum CustomerLeaveReason { Served, TimedOut }

    /// <summary>Which recipes customers may order.</summary>
    public enum OrderPool
    {
        /// <summary>Regular recipes + secret recipes the player has unlocked (default, always cookable).</summary>
        AvailableRecipes,
        /// <summary>Regular recipes only.</summary>
        RegularOnly,
        /// <summary>Everything, including locked secrets (harder; forces experimenting).</summary>
        AllRecipes
    }

    /// <summary>Runtime data for one customer at the window.</summary>
    public class Customer
    {
        public int Number;
        public int SlotIndex;
        public Sprite Sprite;
        public RecipeData Recipe;
        public float Patience;
        public float Remaining;
        public bool PatienceWarned;

        public DishData Dish => Recipe != null ? Recipe.Output : null;
        public float Normalized => Patience > 0f ? Mathf.Clamp01(Remaining / Patience) : 0f;
    }

    /// <summary>
    /// Keeps up to one customer per slot (2 slots = 2 customers) at the window. Each customer
    /// orders a random dish and has a patience timer; on timeout they leave, and after a
    /// short delay a new customer (different sprite when possible) takes the slot.
    /// KitchenHud asks this manager who should receive a finished dish.
    /// </summary>
    public class CustomerOrderManager : MonoBehaviour
    {
        [Serializable]
        public class Slot
        {
            [Tooltip("World position the customer stands at (bubble follows this).")]
            public Transform anchor;
            public SpriteRenderer body;
            public CustomerSlotUI bubble;

            [NonSerialized] public Customer customer;
            [NonSerialized] public float respawnTimer;
            [NonSerialized] public Coroutine animation;
        }

        [Header("References")]
        [SerializeField] private PrototypeKitchenState state;
        [SerializeField] private GameDatabase database;
        [SerializeField] private Camera worldCamera;

        [Header("Customers")]
        [SerializeField] private List<Slot> slots = new List<Slot>();
        [SerializeField] private List<Sprite> customerSprites = new List<Sprite>();

        [Header("Orders")]
        [SerializeField] private OrderPool orderPool = OrderPool.AvailableRecipes;
        [Tooltip("Try not to give two waiting customers the same dish.")]
        [SerializeField] private bool preferDistinctOrders = true;

        [Header("Timing (seconds)")]
        [SerializeField] private Vector2 patienceRange = new Vector2(45f, 70f);
        [Tooltip("Extra patience per recipe QTE difficulty (harder dishes take longer).")]
        [SerializeField] private float patiencePerDifficulty = 5f;
        [SerializeField] private Vector2 respawnDelayRange = new Vector2(2f, 4f);
        [SerializeField] private float firstSpawnDelay = 1f;
        [Tooltip("Delay between the first customers so they don't arrive together.")]
        [SerializeField] private float spawnStagger = 2.5f;

        [Header("Mode rules")]
        [SerializeField] private bool spawnInExperimentMode;
        [SerializeField] private bool freezeTimersInExperimentMode = true;
        [Tooltip("Pause patience while a QTE runs (off = customers keep waiting while you cook).")]
        [SerializeField] private bool freezeTimersWhileCooking;

        [Header("Sound")]
        [Tooltip("Plays the patience warning once when this fraction of patience is left (0.15 = when the bar turns red).")]
        [SerializeField, Range(0f, 1f)] private float patienceWarningFraction = 0.15f;

        [Header("Reward")]
        [Tooltip("Tip for serving fast: full amount at full patience, 0 at the last second.")]
        [SerializeField, Min(0)] private int maxPatienceTip = 5;

        [Header("Animation")]
        [SerializeField] private float enterDuration = 0.35f;
        [SerializeField] private float exitDuration = 0.35f;
        [SerializeField] private float enterRise = 0.8f;

        public event Action<Customer> CustomerArrived;
        public event Action<Customer, CustomerLeaveReason> CustomerLeft;
        public event Action<Customer> CustomerClicked;

        private readonly HashSet<object> pausers = new HashSet<object>();
        private bool experimentMode;
        private bool cooking;
        private Sprite lastSprite;
        private int customerCounter;

        public IEnumerable<Customer> ActiveCustomers => slots.Where(s => s.customer != null).Select(s => s.customer);
        public bool TimersFrozen => pausers.Count > 0 || (experimentMode && freezeTimersInExperimentMode) || (cooking && freezeTimersWhileCooking);

        private GameDatabase Db => database != null ? database : state != null ? state.Database : null;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot.body != null) slot.body.enabled = false;
                if (slot.bubble != null)
                {
                    slot.bubble.Hide();
                    slot.bubble.Clicked += c => CustomerClicked?.Invoke(c);
                }
                slot.respawnTimer = firstSpawnDelay + i * spawnStagger;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime; // scaled: pause menus with timeScale 0 freeze customers too
            bool frozen = TimersFrozen;
            bool canSpawn = !experimentMode || spawnInExperimentMode;

            foreach (var slot in slots)
            {
                if (slot.customer == null)
                {
                    if (!canSpawn || frozen) continue;
                    slot.respawnTimer -= dt;
                    if (slot.respawnTimer <= 0f) Spawn(slot);
                    continue;
                }

                if (!frozen)
                {
                    slot.customer.Remaining -= dt;
                    if (slot.customer.Remaining <= 0f)
                    {
                        Leave(slot, CustomerLeaveReason.TimedOut);
                        continue;
                    }
                    if (!slot.customer.PatienceWarned && slot.customer.Normalized <= patienceWarningFraction)
                    {
                        slot.customer.PatienceWarned = true;
                        GameSounds.Play(s => s.patienceLow);
                    }
                }
                if (slot.bubble != null) slot.bubble.Tick(slot.customer, frozen);
            }
        }

        // ---------- Public API ----------

        /// <summary>Waiting customer who ordered this dish with the least time left, or null.</summary>
        public Customer FindBestMatch(DishData dish)
        {
            if (dish == null) return null;
            return ActiveCustomers.Where(c => c.Dish == dish).OrderBy(c => c.Remaining).FirstOrDefault();
        }

        public bool IsWaiting(Customer customer) => customer != null && slots.Any(s => s.customer == customer);

        public int PatienceTip(Customer customer)
        {
            return customer == null ? 0 : Mathf.RoundToInt(maxPatienceTip * customer.Normalized);
        }

        /// <summary>Marks the customer served and frees the slot. Returns false if they already left.</summary>
        public bool Serve(Customer customer)
        {
            var slot = slots.FirstOrDefault(s => s.customer == customer);
            if (slot == null) return false;
            Leave(slot, CustomerLeaveReason.Served);
            return true;
        }

        public void SetExperimentMode(bool value) => experimentMode = value;
        public void SetCooking(bool value) => cooking = value;
        public void Pause(object owner) { if (owner != null) pausers.Add(owner); }
        public void Resume(object owner) { if (owner != null) pausers.Remove(owner); }

        // ---------- Spawning ----------

        private void Spawn(Slot slot)
        {
            RecipeData recipe = PickRecipe();
            if (recipe == null)
            {
                slot.respawnTimer = 1f; // nothing orderable yet; try again shortly
                return;
            }

            var customer = new Customer
            {
                Number = ++customerCounter,
                SlotIndex = slots.IndexOf(slot),
                Sprite = PickSprite(),
                Recipe = recipe
            };
            customer.Patience = UnityEngine.Random.Range(patienceRange.x, patienceRange.y) + patiencePerDifficulty * (recipe.QteDifficulty - 1);
            customer.Remaining = customer.Patience;
            lastSprite = customer.Sprite;
            slot.customer = customer;

            if (slot.body != null)
            {
                slot.body.sprite = customer.Sprite;
                Animate(slot, Enter(slot));
            }
            if (slot.bubble != null) slot.bubble.Show(customer, slot.anchor, worldCamera);
            GameSounds.Play(s => s.customerArrive);
            CustomerArrived?.Invoke(customer);
        }

        private void Leave(Slot slot, CustomerLeaveReason reason)
        {
            var customer = slot.customer;
            slot.customer = null;
            slot.respawnTimer = UnityEngine.Random.Range(respawnDelayRange.x, respawnDelayRange.y);
            if (slot.bubble != null) slot.bubble.Hide();
            if (slot.body != null) Animate(slot, Exit(slot, reason == CustomerLeaveReason.Served));
            if (reason == CustomerLeaveReason.Served) GameSounds.Play(s => s.customerHappy);
            else GameSounds.Play(s => s.customerAngry);
            CustomerLeft?.Invoke(customer, reason);
        }

        private RecipeData PickRecipe()
        {
            var db = Db;
            if (db == null) return null;
            RecipeBook book = state != null ? state.RecipeBook : null;

            var pool = db.Recipes.Where(r => r != null && r.Output != null && Allowed(r, book)).ToList();
            if (pool.Count == 0) return null;
            if (preferDistinctOrders)
            {
                var taken = new HashSet<DishData>(ActiveCustomers.Select(c => c.Dish));
                var distinct = pool.Where(r => !taken.Contains(r.Output)).ToList();
                if (distinct.Count > 0) pool = distinct;
            }
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        private bool Allowed(RecipeData recipe, RecipeBook book)
        {
            switch (orderPool)
            {
                case OrderPool.RegularOnly: return !recipe.IsSecret;
                case OrderPool.AllRecipes: return true;
                default: return !recipe.IsSecret || (book != null && book.IsUnlocked(recipe.Id));
            }
        }

        private Sprite PickSprite()
        {
            var all = customerSprites.Where(s => s != null).ToList();
            if (all.Count == 0) return null;
            var active = new HashSet<Sprite>(ActiveCustomers.Select(c => c.Sprite));
            var best = all.Where(s => s != lastSprite && !active.Contains(s)).ToList();
            if (best.Count == 0) best = all.Where(s => s != lastSprite).ToList();
            if (best.Count == 0) best = all;
            return best[UnityEngine.Random.Range(0, best.Count)];
        }

        // ---------- Animation ----------

        private void Animate(Slot slot, IEnumerator routine)
        {
            if (slot.animation != null) StopCoroutine(slot.animation);
            slot.animation = StartCoroutine(routine);
        }

        private IEnumerator Enter(Slot slot)
        {
            Transform t = slot.body.transform;
            slot.body.enabled = true;
            for (float e = 0; e < enterDuration; e += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - e / enterDuration, 3f);
                t.localPosition = Vector3.down * enterRise * (1f - k);
                SetAlpha(slot.body, k);
                yield return null;
            }
            t.localPosition = Vector3.zero;
            SetAlpha(slot.body, 1f);
            slot.animation = null;
        }

        private IEnumerator Exit(Slot slot, bool happy)
        {
            Transform t = slot.body.transform;
            Vector3 start = t.localPosition;
            for (float e = 0; e < exitDuration; e += Time.unscaledDeltaTime)
            {
                float k = e / exitDuration;
                float hop = happy ? Mathf.Sin(k * Mathf.PI) * 0.5f : 0f;
                t.localPosition = start + Vector3.up * hop + Vector3.down * enterRise * k * k;
                SetAlpha(slot.body, 1f - k);
                yield return null;
            }
            slot.body.enabled = false;
            t.localPosition = Vector3.zero;
            SetAlpha(slot.body, 1f);
            slot.animation = null;
        }

        private static void SetAlpha(SpriteRenderer sr, float a)
        {
            Color c = sr.color;
            c.a = a;
            sr.color = c;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (patienceRange.y < patienceRange.x) patienceRange.y = patienceRange.x;
            if (respawnDelayRange.y < respawnDelayRange.x) respawnDelayRange.y = respawnDelayRange.x;
        }
#endif
    }
}
