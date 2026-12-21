using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Lapisan warna tipis di atas dunia yang mengikuti fase waktu: pagi bening, siang-sore hangat, malam gelap.
    /// Dipakai di scene luar ruangan versi kota (Home, City) yang gambarnya selalu siang.
    /// Pasang di Image layar penuh pada Canvas yang urutannya di bawah HUD (tidak menangkap klik).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class TintFase : MonoBehaviour
    {
        [Tooltip("Warna lapisan per fase. Alpha = seberapa kuat.")]
        [SerializeField] private Color pagi = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color siangSore = new Color(1f, 0.55f, 0.2f, 0.14f);
        [SerializeField] private Color malam = new Color(0.05f, 0.07f, 0.25f, 0.5f);
        [Tooltip("Lama perubahan warna saat fase berganti (detik).")]
        [SerializeField] private float lamaTransisi = 1.5f;

        private Image image;
        private GameManager gm;
        private Color target;

        private void Awake()
        {
            image = GetComponent<Image>();
            image.raycastTarget = false;
        }

        private void OnEnable()
        {
            gm = GameManager.Instance;
            target = gm != null ? ColorFor(gm.Phase) : pagi;
            image.color = target; // langsung, tanpa transisi saat scene dibuka
            if (gm != null) gm.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            if (gm != null) gm.PhaseChanged -= OnPhaseChanged;
            gm = null;
        }

        private void OnPhaseChanged(GamePhase phase) => target = ColorFor(phase);

        private void Update()
        {
            if (image.color == target) return;
            float step = lamaTransisi <= 0f ? 1f : Time.unscaledDeltaTime / lamaTransisi;
            image.color = Vector4.MoveTowards(image.color, target, step);
        }

        private Color ColorFor(GamePhase phase) =>
            phase == GamePhase.Malam ? malam : phase == GamePhase.SiangSore ? siangSore : pagi;
    }
}
