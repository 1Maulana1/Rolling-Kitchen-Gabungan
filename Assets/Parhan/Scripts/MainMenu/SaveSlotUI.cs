using System;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.MainMenu
{
    /// <summary>
    /// One row of the save-slot table. Empty: "Slot N" + pen icon, delete disabled.
    /// Filled: "Hari N" + real save time + delete. Icons fall back to text labels
    /// until the pen / trash sprites are assigned.
    /// </summary>
    [DisallowMultipleComponent]
    public class SaveSlotUI : MonoBehaviour
    {
        [Header("UI")]
        [Tooltip("The whole row; clicking it starts or continues this slot.")]
        [SerializeField] private Button slotButton;
        [SerializeField] private Text titleText;
        [SerializeField] private Text timeText;

        [Header("Pen (empty slot)")]
        [SerializeField] private Image editIcon;
        [Tooltip("Shown instead of the icon while no pen sprite is assigned.")]
        [SerializeField] private Text editLabel;
        [SerializeField] private Sprite penSprite;

        [Header("Trash (delete)")]
        [SerializeField] private Button deleteButton;
        [SerializeField] private Image deleteIcon;
        [Tooltip("Shown instead of the icon while no trash sprite is assigned.")]
        [SerializeField] private Text deleteLabel;
        [SerializeField] private Sprite trashSprite;

        [Header("Texts")]
        [SerializeField] private string emptyFormat = "Slot {0}";
        [SerializeField] private string dayFormat = "Hari {0}";
        [SerializeField] private string timeFormat = "dd/MM/yyyy HH:mm";

        public event Action<SaveSlotUI> Clicked;
        public event Action<SaveSlotUI> DeleteClicked;

        /// <summary>0-based slot index this row shows.</summary>
        public int Index { get; private set; }
        public bool IsEmpty { get; private set; } = true;

        private void Awake()
        {
            if (slotButton == null) slotButton = GetComponent<Button>();
            if (slotButton != null) slotButton.onClick.AddListener(OnSlotClicked);
            if (deleteButton != null) deleteButton.onClick.AddListener(OnDeleteClicked);
            UiHoverSound.AddTo(slotButton, deleteButton);
            ApplyIcon(editIcon, editLabel, penSprite);
            ApplyIcon(deleteIcon, deleteLabel, trashSprite);
        }

        private void OnDestroy()
        {
            if (slotButton != null) slotButton.onClick.RemoveListener(OnSlotClicked);
            if (deleteButton != null) deleteButton.onClick.RemoveListener(OnDeleteClicked);
        }

        private void OnSlotClicked() => Clicked?.Invoke(this);

        private void OnDeleteClicked()
        {
            if (!IsEmpty) DeleteClicked?.Invoke(this);
        }

        /// <summary>Shows <paramref name="data"/>, or the empty state when it is null.</summary>
        public void Refresh(int index, SaveSlotData data)
        {
            Index = index;
            IsEmpty = data == null;

            if (titleText != null)
                titleText.text = IsEmpty ? string.Format(emptyFormat, index + 1) : string.Format(dayFormat, data.day);
            if (timeText != null)
            {
                timeText.gameObject.SetActive(!IsEmpty);
                if (!IsEmpty) timeText.text = data.SavedAt.ToString(timeFormat);
            }

            SetVisible(editIcon, editLabel, penSprite, IsEmpty);
            if (deleteButton != null) deleteButton.interactable = !IsEmpty;
        }

        public void SetInteractable(bool value)
        {
            if (slotButton != null) slotButton.interactable = value;
            if (deleteButton != null) deleteButton.interactable = value && !IsEmpty;
        }

        // ---------- Helpers ----------

        private static void ApplyIcon(Image icon, Text label, Sprite sprite)
        {
            if (icon != null && sprite != null) icon.sprite = sprite;
            SetVisible(icon, label, sprite, true);
        }

        /// <summary>Shows the icon if it has a sprite, otherwise the text label.</summary>
        private static void SetVisible(Image icon, Text label, Sprite sprite, bool visible)
        {
            bool useIcon = icon != null && (sprite != null || icon.sprite != null);
            if (icon != null) icon.gameObject.SetActive(visible && useIcon);
            if (label != null) label.gameObject.SetActive(visible && !useIcon);
        }
    }
}
