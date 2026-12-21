using RollingKitchenParhan.Economy;
using UnityEngine;

namespace RollingKitchenParhan.Market
{
    /// <summary>
    /// Trigger in front of a stall: shows the prompt and acts on E.
    /// Proyek gabungan: bila <see cref="openLocalMarket"/> aktif, E membawa pemain ke scene Pasar
    /// versi lokal (hanya buka di fase Pagi). Bila tidak, membuka toko versi Parhan seperti semula.
    /// </summary>
    [DisallowMultipleComponent]
    public class MarketStallZone : PlayerInteractZone2D
    {
        [SerializeField] private MarketStall stall;

        [Header("Pasar versi lokal (proyek gabungan)")]
        [SerializeField] private bool openLocalMarket = true;
        [SerializeField] private string marketScene = "Pasar";
        [Tooltip("Kosong: memakai ConfirmationModal pertama di scene.")]
        [SerializeField] private ConfirmationModal confirmationModal;
        [TextArea(2, 4)]
        [SerializeField] private string enterMessage = "Masuk ke pasar untuk belanja bahan?";
        [TextArea(2, 4)]
        [SerializeField] private string closedMessage = "Pasar hanya buka pagi hari.\nDatang lagi besok pagi.";

        private bool awaitingConfirm;

        // The shop UI should use GameplayInputLock while open; the base class respects it.
        protected override bool IsBusy => awaitingConfirm;

        protected override void OnInteract()
        {
            if (!openLocalMarket)
            {
                if (stall != null) stall.Open();
                return;
            }

            if (confirmationModal == null) confirmationModal = FindAnyObjectByType<ConfirmationModal>(FindObjectsInactive.Include);
            bool open = GameEconomy.Phase == GamePhase.Pagi;
            if (confirmationModal == null)
            {
                if (open) EnterMarket();
                return;
            }

            awaitingConfirm = open
                ? confirmationModal.Show(enterMessage, EnterMarket, Cancelled)
                : confirmationModal.Show(closedMessage, Cancelled, Cancelled, "Oke", "Tutup");
        }

        private void EnterMarket()
        {
            awaitingConfirm = false;
            SceneTransition.TryLoad(marketScene, null, this);
        }

        private void Cancelled()
        {
            awaitingConfirm = false;
            ArmCooldown();
        }

        protected override void OnPlayerExited()
        {
            if (!awaitingConfirm) return;
            awaitingConfirm = false;
            if (confirmationModal != null) confirmationModal.Dismiss();
        }
    }
}
