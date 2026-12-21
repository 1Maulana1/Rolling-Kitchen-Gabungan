using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.MainMenu
{
    /// <summary>
    /// Main menu: "Mulai Game" opens the save-slot table, "Setelan" (coming later) shows a message,
    /// "Keluar" quits at once. An empty slot creates a day-1 save and starts Inside-Home; a filled slot
    /// becomes the active slot and also goes to Inside-Home until loading exists.
    /// Escape or "Kembali" closes the table.
    /// </summary>
    [DisallowMultipleComponent]
    public class MainMenuController : MonoBehaviour
    {
        [Header("Main buttons")]
        [SerializeField] private Button mulaiGameButton;
        [SerializeField] private Button setelanButton;
        [SerializeField] private Button keluarButton;

        [Header("Save slots")]
        [Tooltip("Panel with the slot table. Hidden until \"Mulai Game\" is clicked.")]
        [SerializeField] private GameObject saveSlotPanel;
        [SerializeField] private List<SaveSlotUI> slots = new List<SaveSlotUI>();
        [SerializeField] private Button kembaliButton;
        [Tooltip("Optional. Without it, delete happens without asking.")]
        [SerializeField] private ConfirmationModal confirmation;

        [Header("Message (optional)")]
        [SerializeField] private Text messageText;

        [Header("Keys")]
        [SerializeField] private KeyCode backKey = KeyCode.Escape;

        [Header("Scenes & texts")]
        [SerializeField] private string newGameScene = SceneTransition.InsideHome;
        [SerializeField] private string deleteMessage = "Hapus save di slot {0}?\nData tidak bisa dikembalikan.";
        [SerializeField] private string settingsMessage = "Setelan akan segera hadir.";
        [SerializeField] private string saveFailedMessage = "Gagal membuat save di slot {0}.";

        public bool SlotsOpen => saveSlotPanel != null && saveSlotPanel.activeSelf;

        private Coroutine messageRoutine;

        private void Awake()
        {
            if (mulaiGameButton != null) mulaiGameButton.onClick.AddListener(OpenSlots);
            if (setelanButton != null) setelanButton.onClick.AddListener(OpenSettings);
            if (keluarButton != null) keluarButton.onClick.AddListener(Quit);
            if (kembaliButton != null) kembaliButton.onClick.AddListener(CloseSlots);
            UiHoverSound.AddTo(mulaiGameButton, setelanButton, keluarButton, kembaliButton);

            foreach (var slot in slots)
            {
                if (slot == null) continue;
                slot.Clicked += OnSlotClicked;
                slot.DeleteClicked += OnDeleteClicked;
            }
            if (saveSlotPanel != null) saveSlotPanel.SetActive(false);
            if (messageText != null) messageText.text = "";
        }

        private void OnDestroy()
        {
            foreach (var slot in slots)
            {
                if (slot == null) continue;
                slot.Clicked -= OnSlotClicked;
                slot.DeleteClicked -= OnDeleteClicked;
            }
        }

        private bool ModalOwnsInput => ConfirmationModal.AnyOpen || ConfirmationModal.LastClosedFrame == Time.frameCount;

        private void Update()
        {
            if (SlotsOpen && !ModalOwnsInput && !SceneTransition.IsLoading && ParhanInput.GetKeyDown(backKey)) CloseSlots();
        }

        // ---------- Main buttons ----------

        public void OpenSlots()
        {
            if (saveSlotPanel == null || SceneTransition.IsLoading) return;
            RefreshSlots();
            saveSlotPanel.SetActive(true);
            saveSlotPanel.transform.SetAsLastSibling();
            UIGuard.EnsureEventSystem();
            UIGuard.ClearSelection();
        }

        public void CloseSlots()
        {
            if (saveSlotPanel == null || ModalOwnsInput || SceneTransition.IsLoading) return;
            saveSlotPanel.SetActive(false);
            UIGuard.ClearSelection();
        }

        private void OpenSettings() => ShowMessage(settingsMessage);

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Slots ----------

        private void RefreshSlots()
        {
            for (int i = 0; i < slots.Count; i++) RefreshSlot(i);
        }

        private void RefreshSlot(int index)
        {
            if (index < 0 || index >= slots.Count || slots[index] == null) return;
            SaveSlotStore.TryLoad(index, out SaveSlotData data);
            slots[index].Refresh(index, data);
        }

        private void OnSlotClicked(SaveSlotUI slot)
        {
            if (ModalOwnsInput || SceneTransition.IsLoading) return;
            int index = slot.Index;

            if (slot.IsEmpty && SaveSlotStore.CreateNew(index) == null)
            {
                ShowMessage(string.Format(saveFailedMessage, index + 1));
                return;
            }
            SaveSlotStore.ActiveSlot = index;

            if (!SceneTransition.TryLoad(newGameScene, null, this))
            {
                ShowMessage($"Scene '{newGameScene}' belum ada di Build Settings.");
                RefreshSlot(index);
            }
        }

        private void OnDeleteClicked(SaveSlotUI slot)
        {
            if (ModalOwnsInput || SceneTransition.IsLoading || slot.IsEmpty) return;
            int index = slot.Index;
            if (confirmation == null) DeleteSlot(index);
            else confirmation.Show(string.Format(deleteMessage, index + 1), () => DeleteSlot(index));
        }

        private void DeleteSlot(int index)
        {
            SaveSlotStore.Delete(index);
            RefreshSlot(index);
        }

        // ---------- Helpers ----------

        private void ShowMessage(string text)
        {
            if (messageText == null)
            {
                Debug.LogWarning("[MainMenu] " + text, this);
                return;
            }
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(text));
        }

        private IEnumerator MessageRoutine(string text)
        {
            messageText.text = text;
            yield return new WaitForSecondsRealtime(3f);
            messageText.text = "";
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (saveSlotPanel != null && saveSlotPanel == gameObject)
                Debug.LogWarning($"{name}: Save Slot Panel must be a child, not the controller itself.", this);
            if (slots.Count > SaveSlotStore.SlotCount)
                Debug.LogWarning($"{name}: only {SaveSlotStore.SlotCount} save slots exist; extra rows stay empty.", this);
            SceneTransition.WarnIfNotInBuild(newGameScene, this);
        }
#endif
    }
}
