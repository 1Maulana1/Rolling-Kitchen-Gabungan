using UnityEngine;
using UnityEngine.InputSystem;

namespace RollingKitchen
{
    /// <summary>
    /// Buka/tutup buku resep dengan tombol pintas (bawaan B atau Tab) tanpa harus mendekati meja buku.
    /// Dipakai di scene versi kota (Home, City). Isi dan teks buku memakai RecipeBookStand di objek yang sama,
    /// jadi resep yang tampil sama persis dengan buku resep di ruang tamu Rumah.
    /// </summary>
    [RequireComponent(typeof(RecipeBookStand))]
    public class RecipeBookHotkey : MonoBehaviour
    {
        [SerializeField] private Key tombol = Key.B;
        [SerializeField] private Key tombolLain = Key.Tab;

        private RecipeBookStand book;
        private bool openedByMe;

        private void Awake() => book = GetComponent<RecipeBookStand>();

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !(Pressed(kb, tombol) || Pressed(kb, tombolLain))) return;

            if (openedByMe && InfoPanel.IsOpen)
            {
                InfoPanel.Hide();
                openedByMe = false;
                return;
            }
            openedByMe = false;

            // Jangan menimpa panel, dialog, popup, atau menu lain yang sedang terbuka.
            if (InfoPanel.IsOpen || GameInput.Locked || GameplayInputLock.IsLocked || ConfirmationModal.AnyOpen
                || PauseMenu.IsPaused || DialogueOverlay.IsOpen) return;

            book.Interact();
            openedByMe = InfoPanel.IsOpen;
        }

        private static bool Pressed(Keyboard kb, Key key) => key != Key.None && kb[key].wasPressedThisFrame;
    }
}
