using System.Collections.Generic;
using System.Text;
using RollingKitchenParhan.MainMenu;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollingKitchenParhan.Economy
{
    /// <summary>
    /// Penghubung aksi siklus hari (maju fase, tutup hari/tidur, rekap harian, dan auto-save)
    /// agar mudah dipanggil lewat UnityEvent (tombol UI, pintu truk, atau kasur) di Inspector.
    /// </summary>
    public class DayLoopActions : MonoBehaviour
    {
        [Header("Scene Tujuan")]
        [SerializeField] private string homeSceneName = "Inside-Home";
        [SerializeField] private string citySceneName = "City";
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Panel Rekap Harian (Opsional)")]
        [SerializeField] private GameObject recapPanel;
        [SerializeField] private Text recapTitleText;
        [SerializeField] private Text recapDetailText;
        [SerializeField] private Button continueNextDayButton;
        [Tooltip("On: if the Recap texts are too small for their content, stretch them over the Recap panel at runtime so no line is cut off.")]
        [SerializeField] private bool autoFitRecapText = true;

        [Header("Event Tambahan")]
        public UnityEvent onPhaseAdvanced;
        public UnityEvent onDayEnded;

        private System.Action pendingContinue;

        private void Awake()
        {
            if (recapPanel != null)
                recapPanel.SetActive(false);

            if (continueNextDayButton != null)
            {
                continueNextDayButton.onClick.RemoveListener(CloseRecapAndContinue);
                continueNextDayButton.onClick.AddListener(CloseRecapAndContinue);
            }
        }

        /// <summary>
        /// Memajukan fase waktu (Pagi -> SiangSore -> Malam).
        /// Jika dipanggil saat Malam, otomatis menutup hari (EndDay).
        /// </summary>
        public void AdvancePhaseAndSave()
        {
            if (GameEconomy.Phase == GamePhase.Malam)
            {
                EndDayAndShowRecap();
                return;
            }

            GameEconomy.AdvancePhase();
            GameEconomy.SaveToActiveSlot();
            onPhaseAdvanced?.Invoke();
        }

        /// <summary>
        /// Mengatur fase waktu secara spesifik (0 = Pagi, 1 = SiangSore, 2 = Malam).
        /// Cocok dipakai saat pemain masuk ke Food Truck untuk mulai berjualan (SiangSore).
        /// </summary>
        public void SetPhaseIndexAndSave(int phaseIndex)
        {
            GamePhase target = (GamePhase)Mathf.Clamp(phaseIndex, 0, 2);
            if (GameEconomy.Phase < target)
            {
                GameEconomy.SetPhase(target);
                GameEconomy.SaveToActiveSlot();
                onPhaseAdvanced?.Invoke();
            }
        }

        /// <summary>
        /// Menutup hari berjalan (selesai berjualan di truk atau tidur di rumah),
        /// menghitung bintang & bahan basi, menyimpan progres, lalu menampilkan Rekap.
        /// </summary>
        public void EndDayAndShowRecap() => EndDayAndShowRecapThen(null);

        /// <summary>
        /// Sama seperti <see cref="EndDayAndShowRecap"/>, tetapi setelah tombol "Lanjut" ditekan menjalankan
        /// <paramref name="onContinue"/> (mis. pindah scene lewat SceneTransition) alih-alih memuat scene rumah.
        /// Jika game sudah selesai (Menang/Kalah/Bangkrut), tetap kembali ke Main Menu.
        /// </summary>
        public void EndDayAndShowRecapThen(System.Action onContinue)
        {
            // Cegah EndDay ganda (mis. OnClick Inspector + kode memanggil bersamaan).
            if (recapPanel != null && recapPanel.activeSelf) return;

            pendingContinue = onContinue;
            int finishedDay = GameEconomy.Day;
            List<KeyValuePair<string, int>> spoiled = GameEconomy.EndDay();
            GameEconomy.SaveToActiveSlot();
            onDayEnded?.Invoke();

            if (recapPanel != null)
            {
                PopulateRecapUI(finishedDay, spoiled);
                recapPanel.SetActive(true);
            }
            else
            {
                HandleAfterRecap();
            }
        }

        private void PopulateRecapUI(int finishedDay, List<KeyValuePair<string, int>> spoiled)
        {
            if (recapTitleText != null)
            {
                recapTitleText.text = GameEconomy.Outcome == GameOutcome.Berjalan
                    ? $"REKAP HARI KE-{finishedDay}"
                    : $"PERMAINAN SELESAI ({GameEconomy.Outcome.ToString().ToUpperInvariant()})";
            }

            if (recapDetailText != null)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Pendapatan Jualan : Rp {GameEconomy.LastDayRevenue:N0} / Rp {GameEconomy.DailyTarget:N0}");
                sb.AppendLine($"Perolehan Bintang : {GameEconomy.LastDayStars} / 3 Bintang");
                if (GameEconomy.LastDayBonus > 0)
                    sb.AppendLine($"Bonus Bintang 3   : +Rp {GameEconomy.LastDayBonus:N0}");
                sb.AppendLine($"Sisa Uang Sekarang: Rp {GameEconomy.Cash:N0}");

                if (spoiled != null && spoiled.Count > 0)
                {
                    sb.AppendLine("\nBahan Kedaluwarsa Dibuang:");
                    foreach (var item in spoiled)
                        sb.AppendLine($"- {item.Key} ({item.Value}x)");
                }

                if (GameEconomy.Outcome == GameOutcome.Menang)
                    sb.AppendLine("\nSelamat! Target 7 hari berhasil tercapai.");
                else if (GameEconomy.Outcome == GameOutcome.Bangkrut)
                    sb.AppendLine("\nUang habis (Bangkrut).");
                else if (GameEconomy.Outcome == GameOutcome.Kalah)
                    sb.AppendLine("\nTarget tidak tercapai / batas hari gagal terlampaui.");

                recapDetailText.text = sb.ToString();
            }

            if (autoFitRecapText) FitRecapTexts();
        }

        /// <summary>
        /// Legacy Text with Vertical Overflow = Truncate silently hides lines that do not fit its rect
        /// (e.g. a 160x30 box shows only "Pendapatan"). Stretch title/detail over the panel when needed.
        /// </summary>
        private void FitRecapTexts()
        {
            if (recapPanel == null) return;

            if (recapTitleText != null && !Fits(recapTitleText))
            {
                RectTransform rt = recapTitleText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(-80f, 44f);
                rt.anchoredPosition = new Vector2(0f, -24f);
                recapTitleText.alignment = TextAnchor.MiddleCenter;
                recapTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            if (recapDetailText != null && !Fits(recapDetailText))
            {
                RectTransform rt = recapDetailText.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = new Vector2(48f, 72f);   // room for the "Lanjut" button
                rt.offsetMax = new Vector2(-48f, -80f); // room for the title
                recapDetailText.horizontalOverflow = HorizontalWrapMode.Wrap;
                recapDetailText.verticalOverflow = VerticalWrapMode.Overflow;
            }
        }

        private static bool Fits(Text text)
        {
            Canvas.ForceUpdateCanvases();
            Rect r = text.rectTransform.rect;
            var settings = text.GetGenerationSettings(new Vector2(r.width, 0f));
            float neededHeight = text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit;
            return neededHeight <= r.height + 0.5f;
        }

        /// <summary>Dipanggil tombol "Lanjut Hari Berikutnya" di Panel Rekap.</summary>
        public void CloseRecapAndContinue()
        {
            if (recapPanel != null)
                recapPanel.SetActive(false);

            HandleAfterRecap();
        }

        private void HandleAfterRecap()
        {
            System.Action next = pendingContinue;
            pendingContinue = null;

            if (GameEconomy.Outcome != GameOutcome.Berjalan)
            {
                // Kembali ke Main Menu jika kampanye 7 hari sudah Menang / Kalah / Bangkrut
                if (!string.IsNullOrEmpty(mainMenuSceneName))
                    SceneManager.LoadScene(mainMenuSceneName);
                return;
            }

            if (next != null)
            {
                next();
                return;
            }

            // Pindah ke scene rumah (Inside-Home) untuk memulai pagi hari berikutnya
            if (!string.IsNullOrEmpty(homeSceneName) && SceneManager.GetActiveScene().name != homeSceneName)
                SceneManager.LoadScene(homeSceneName);
        }
    }
}