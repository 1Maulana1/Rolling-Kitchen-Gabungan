using System;
using System.Collections;
using RollingKitchenParhan.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// World-space mouse drag: press on a FridgeIngredient, drag its ghost onto a
    /// CookingStation, release to add it. Uses Camera.ScreenToWorldPoint + Physics2D.OverlapPointAll,
    /// so fridge items and stations only need a (trigger) Collider2D.
    /// A short click on a station (without dragging) raises StationClicked, used to cook.
    /// One instance per scene.
    /// </summary>
    public class IngredientDragController : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private PrototypeKitchenState state;

        [Header("Ghost")]
        [SerializeField] private int ghostSortingOrder = 50;
        [SerializeField] private float ghostScale = 1.25f;
        [SerializeField, Range(0f, 1f)] private float pickedAlpha = 0.35f;
        [SerializeField] private float flyDuration = 0.14f;

        [Header("Click")]
        [Tooltip("Max cursor travel (world units) for a press/release on a station to count as a click.")]
        [SerializeField] private float clickMaxDistance = 0.5f;

        /// <summary>(message, isError) for the HUD status line.</summary>
        public event Action<string, bool> Message;
        public event Action<CookingStation> StationClicked;
        public event Action<CookingStation, IngredientData> IngredientAdded;
        /// <summary>Fridge item under the cursor (null when none). For tooltips.</summary>
        public event Action<FridgeIngredient> HoverChanged;

        private FridgeIngredient[] items = Array.Empty<FridgeIngredient>();
        private FridgeIngredient dragging;
        private Transform ghost;
        private CookingStation hoveredStation;
        private FridgeIngredient hoveredItem;
        private CookingStation pressedStation;
        private Vector3 pressWorld;

        public bool IsDragging => dragging != null;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            items = FindObjectsByType<FridgeIngredient>(FindObjectsInactive.Include);
        }

        private void OnEnable() { if (state != null) state.Changed += RefreshItems; }
        private void OnDisable()
        {
            if (state != null) state.Changed -= RefreshItems;
            CancelDrag();
        }

        private void Start() => RefreshItems();

        public void RefreshItems()
        {
            foreach (var item in items)
                if (item != null) item.RefreshStock(state == null || state.IsInStock(item.Ingredient));
        }

        private static bool Blocked => GameplayInputLock.IsLocked || ConfirmationModal.AnyOpen;

        private void Update()
        {
            if (worldCamera == null) return;
            if (Blocked)
            {
                CancelDrag();
                pressedStation = null;
                SetHoveredItem(null);
                return;
            }

            Vector3 world = MouseWorld();

            if (ParhanInput.GetMouseButtonDown(0) && !PointerOverUI()) OnPress(world);

            if (dragging != null)
            {
                ghost.position = world;
                SetHoveredStation(Find<CookingStation>(world));
                if (ParhanInput.GetMouseButtonUp(0)) Drop();
                return;
            }

            SetHoveredItem(PointerOverUI() ? null : Find<FridgeIngredient>(world));

            if (pressedStation != null && ParhanInput.GetMouseButtonUp(0))
            {
                var station = Find<CookingStation>(world);
                if (station == pressedStation && (world - pressWorld).sqrMagnitude <= clickMaxDistance * clickMaxDistance)
                    StationClicked?.Invoke(station);
                pressedStation = null;
            }
        }

        private void OnPress(Vector3 world)
        {
            var item = Find<FridgeIngredient>(world);
            if (item != null)
            {
                if (item.Ingredient == null) return;
                if (state != null && !state.IsInStock(item.Ingredient))
                {
                    Message?.Invoke($"Stok {item.Ingredient.DisplayName} habis!", true);
                    GameSounds.Play(s => s.wrong);
                    return;
                }
                dragging = item;
                GameSounds.Play(s => s.pickUp);
                item.SetPicked(true, pickedAlpha);
                ghost = item.CreateGhost(ghostSortingOrder);
                ghost.localScale = Vector3.one * ghostScale;
                ghost.position = world;
                SetHoveredItem(null);
                return;
            }

            pressedStation = Find<CookingStation>(world);
            pressWorld = world;
        }

        private void Drop()
        {
            var item = dragging;
            var station = hoveredStation;
            var g = ghost;
            dragging = null;
            ghost = null;
            SetHoveredStation(null);

            if (station == null)
            {
                StartCoroutine(Fly(g, item.transform.position, ghostScale, () => item.SetPicked(false)));
                return;
            }

            if (TryPlace(item, station))
            {
                item.SetPicked(false);
                StartCoroutine(Fly(g, station.transform.position, 0.3f, null));
                return;
            }
            StartCoroutine(Fly(g, item.transform.position, ghostScale, () => item.SetPicked(false)));
        }

        /// <summary>
        /// Validates and places one ingredient into a station (stock, duplicates, capacity),
        /// consumes stock and plays the bounce or reject feedback. Used by drag-and-drop;
        /// also usable for keyboard shortcuts (e.g. keys 1–8).
        /// </summary>
        public bool TryPlace(FridgeIngredient item, CookingStation station)
        {
            if (item == null || item.Ingredient == null || station == null) return false;
            string reason = RejectReason(station, item.Ingredient);
            if (reason == null && station.TryAddIngredient(item.Ingredient))
            {
                if (state != null) state.TryConsume(item.Ingredient);
                if (station.TryGetComponent(out StationFeedback fb)) fb.Bounce();
                GameSounds.Play(s => s.drop);
                IngredientAdded?.Invoke(station, item.Ingredient);
                return true;
            }
            Message?.Invoke(reason ?? $"{item.Ingredient.DisplayName} tidak bisa dimasukkan.", true);
            if (station.TryGetComponent(out StationFeedback reject)) reject.Reject();
            GameSounds.Play(s => s.wrong);
            return false;
        }

        private string RejectReason(CookingStation station, IngredientData ingredient)
        {
            string tool = station.Utensil != null ? station.Utensil.DisplayName : station.name;
            if (station.IsCooking) return $"{tool} sedang dipakai memasak.";
            if (Contains(station, ingredient)) return $"{ingredient.DisplayName} sudah ada di {tool}.";
            if (station.Utensil != null && station.Placed.Count >= station.Utensil.MaxIngredients)
                return $"{tool} sudah penuh ({station.Utensil.MaxIngredients} bahan).";
            if (state != null && !state.IsInStock(ingredient)) return $"Stok {ingredient.DisplayName} habis!";
            return null;
        }

        private static bool Contains(CookingStation station, IngredientData ingredient)
        {
            foreach (var placed in station.Placed) if (placed == ingredient) return true;
            return false;
        }

        private void CancelDrag()
        {
            if (dragging != null) dragging.SetPicked(false);
            if (ghost != null) Destroy(ghost.gameObject);
            dragging = null;
            ghost = null;
            SetHoveredStation(null);
        }

        private IEnumerator Fly(Transform target, Vector3 to, float endScale, Action done)
        {
            if (target == null) { done?.Invoke(); yield break; }
            Vector3 from = target.position;
            float startScale = target.localScale.x;
            for (float t = 0; t < flyDuration && target != null; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / flyDuration, 3f);
                target.position = Vector3.LerpUnclamped(from, to, k);
                target.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, k);
                yield return null;
            }
            if (target != null) Destroy(target.gameObject);
            done?.Invoke();
        }

        private void SetHoveredStation(CookingStation station)
        {
            if (station == hoveredStation) return;
            if (hoveredStation != null && hoveredStation.TryGetComponent(out StationFeedback oldFb)) oldFb.SetHighlight(false);
            hoveredStation = station;
            if (station != null && station.TryGetComponent(out StationFeedback fb)) fb.SetHighlight(true);
        }

        private void SetHoveredItem(FridgeIngredient item)
        {
            if (item == hoveredItem) return;
            hoveredItem = item;
            HoverChanged?.Invoke(item);
        }

        private T Find<T>(Vector3 world) where T : Component
        {
            foreach (var col in Physics2D.OverlapPointAll(world))
            {
                var c = col.GetComponentInParent<T>();
                if (c != null) return c;
            }
            return null;
        }

        private Vector3 MouseWorld()
        {
            Vector3 m = ParhanInput.mousePosition;
            m.z = -worldCamera.transform.position.z;
            Vector3 w = worldCamera.ScreenToWorldPoint(m);
            w.z = 0f;
            return w;
        }

        private static bool PointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
