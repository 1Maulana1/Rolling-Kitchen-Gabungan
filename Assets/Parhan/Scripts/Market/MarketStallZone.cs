using UnityEngine;

namespace RollingKitchenParhan.Market
{
    /// <summary>Trigger in front of a stall: shows the prompt and opens the shop on E.</summary>
    [DisallowMultipleComponent]
    public class MarketStallZone : PlayerInteractZone2D
    {
        [SerializeField] private MarketStall stall;

        // The shop UI should use GameplayInputLock while open; the base class respects it.
        protected override bool IsBusy => false;

        protected override void OnInteract()
        {
            if (stall != null) stall.Open();
        }
    }
}
