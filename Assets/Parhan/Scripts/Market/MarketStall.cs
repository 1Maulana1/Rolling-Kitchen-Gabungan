using System;
using RollingKitchenParhan.Data;
using UnityEngine;
using UnityEngine.Events;

namespace RollingKitchenParhan.Market
{
    /// <summary>
    /// A market stall in the world. Holds its data, raises an event when the player shops,
    /// and draws in front of or behind the Player depending on who is lower on screen.
    /// Built by Tools/Rolling Kitchen/Market Stalls.
    /// </summary>
    [DisallowMultipleComponent]
    public class MarketStall : MonoBehaviour
    {
        [SerializeField] private MarketStallData data;
        [SerializeField] private SpriteRenderer visual;

        [Header("Sorting")]
        [SerializeField] private bool sortAgainstPlayer = true;
        [SerializeField] private string playerTag = "Player";

        [Header("Hook for the market shop UI")]
        public UnityEvent<MarketStallData> onOpened;

        /// <summary>Raised by any stall, so one shop UI can serve all of them.</summary>
        public static event Action<MarketStall> AnyOpened;

        public MarketStallData Data => data;

        private SpriteRenderer player;
        private Collider2D playerBody;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => AnyOpened = null;

        public void Open()
        {
            if (data == null)
            {
                Debug.LogError($"{name}: assign a MarketStallData.", this);
                return;
            }
            bool handled = AnyOpened != null || (onOpened != null && onOpened.GetPersistentEventCount() > 0);
            onOpened?.Invoke(data);
            AnyOpened?.Invoke(this);
            if (!handled) Debug.Log($"[MarketStall] {data.DisplayName} opened. No shop UI is listening yet.", this);
        }

        private void LateUpdate()
        {
            if (!sortAgainstPlayer || visual == null || data == null) return;
            if (player == null && !FindPlayer()) return;

            float feet = playerBody != null ? playerBody.bounds.min.y : player.bounds.min.y;
            float line = transform.position.y + data.Footprint.center.y * transform.lossyScale.y;
            int order = player.sortingOrder + (feet > line ? 1 : -1);
            if (visual.sortingOrder != order) visual.sortingOrder = order;
        }

        private bool FindPlayer()
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go == null) return false;
            player = go.GetComponentInChildren<SpriteRenderer>();
            playerBody = go.GetComponentInChildren<Collider2D>();
            return player != null;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (data == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.3f, 0.2f);
            Gizmos.DrawWireCube(data.Footprint.center, data.Footprint.size);
            Gizmos.color = new Color(0.3f, 1f, 0.4f);
            Gizmos.DrawWireCube(data.InteractArea.center, data.InteractArea.size);
        }
#endif
    }
}
