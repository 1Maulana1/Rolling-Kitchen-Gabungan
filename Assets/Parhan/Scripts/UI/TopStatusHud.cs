using RollingKitchenParhan.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.UI
{
    /// <summary>
    /// HUD global di pojok layar: menampilkan hari berjalan (Hari X / 7),
    /// fase waktu (Pagi, Siang / Sore, Malam), dan sisa uang secara real-time.
    /// </summary>
    public class TopStatusHud : MonoBehaviour
    {
        [Header("Referensi Teks UI (Legacy Text)")]
        [SerializeField] private Text dayText;
        [SerializeField] private Text phaseText;
        [SerializeField] private Text cashText;
        [SerializeField] private Text cashDeltaText;

        [Header("Background Panel (Replaceable)")]
        [SerializeField] private Image leftPanelBackground;
        [SerializeField] private Image rightPanelBackground;
        [Tooltip("Sprite background untuk LeftDayPanel. Kosongkan jika ingin mengatur langsung di komponen Image.")]
        [SerializeField] private Sprite leftPanelSprite;
        [Tooltip("Sprite background untuk RightDayPanel. Kosongkan jika ingin mengatur langsung di komponen Image.")]
        [SerializeField] private Sprite rightPanelSprite;

        [Header("Format Teks")]
        [SerializeField] private string dayFormat = "HARI {0} / {1}";
        [SerializeField] private string[] phaseLabels = { "PAGI", "SIANG / SORE", "MALAM" };
        [SerializeField] private string cashPrefix = "Rp ";

        [Header("Animasi Selisih Uang")]
        [SerializeField] private float deltaFadeDuration = 1.6f;

        private float deltaTimer;

        private void Awake()
        {
            ApplyPanelSprites();
            if (cashDeltaText != null)
                cashDeltaText.text = "";
        }

        private void OnValidate()
        {
            ApplyPanelSprites();
        }

        /// <summary>Mengganti sprite background panel kiri dan kanan secara dinamis.</summary>
        public void SetPanelSprites(Sprite left, Sprite right)
        {
            leftPanelSprite = left;
            rightPanelSprite = right;
            ApplyPanelSprites();
        }

        public void ApplyPanelSprites()
        {
            ApplyPanelSprite(leftPanelBackground, leftPanelSprite);
            ApplyPanelSprite(rightPanelBackground, rightPanelSprite);
        }

        private static void ApplyPanelSprite(Image target, Sprite sprite)
        {
            if (target == null || sprite == null) return;

            if (target.sprite != sprite)
                target.sprite = sprite;

            Image.Type expectedType = sprite.border.sqrMagnitude > 0f
                ? Image.Type.Sliced
                : Image.Type.Simple;

            if (target.type != expectedType)
                target.type = expectedType;

            if (expectedType == Image.Type.Sliced && !target.fillCenter)
                target.fillCenter = true;
        }

        private void OnEnable()
        {
            GameEconomy.CashChanged += OnCashChanged;
            GameEconomy.DayChanged += OnDayChanged;
            GameEconomy.PhaseChanged += OnPhaseChanged;
            RefreshAll();
        }

        private void OnDisable()
        {
            GameEconomy.CashChanged -= OnCashChanged;
            GameEconomy.DayChanged -= OnDayChanged;
            GameEconomy.PhaseChanged -= OnPhaseChanged;
        }

        private void Update()
        {
            if (cashDeltaText != null && deltaTimer > 0f)
            {
                deltaTimer -= Time.unscaledDeltaTime;
                Color c = cashDeltaText.color;
                c.a = Mathf.Clamp01(deltaTimer / 0.4f);
                cashDeltaText.color = c;
            }
        }

        public void RefreshAll()
        {
            UpdateDay();
            UpdatePhase(GameEconomy.Phase);
            UpdateCash();
        }

        private void OnCashChanged(int delta)
        {
            UpdateCash();

            if (cashDeltaText == null || delta == 0) return;
            cashDeltaText.text = delta > 0 ? $"+{delta}" : delta.ToString();
            cashDeltaText.color = delta > 0 ? RKPalette.Gold : RKPalette.Crimson;
            deltaTimer = deltaFadeDuration;
        }

        private void OnDayChanged(int newDay) => UpdateDay();

        private void OnPhaseChanged(GamePhase newPhase) => UpdatePhase(newPhase);

        private void UpdateDay()
        {
            if (dayText != null)
                dayText.text = string.Format(dayFormat, GameEconomy.Day, GameEconomy.TotalDays);
        }

        private void UpdatePhase(GamePhase phase)
        {
            if (phaseText == null) return;
            int idx = (int)phase;
            phaseText.text = (phaseLabels != null && idx >= 0 && idx < phaseLabels.Length)
                ? phaseLabels[idx]
                : phase.ToString().ToUpperInvariant();
        }

        private void UpdateCash()
        {
            if (cashText != null)
                cashText.text = $"{cashPrefix}{GameEconomy.Cash:N0}";
        }
    }
}