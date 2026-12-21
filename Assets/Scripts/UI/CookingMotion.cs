using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchen
{
    /// <summary>
    /// Gerak alat masak selama memasak: api kompor menyala, uap naik, wajan digoyang, panci bergetar mendidih,
    /// pisau mencincang. Layar yang memasak (Food Truck, Dapur) cukup mengatur <see cref="Aktif"/>.
    /// Semua gerak dibulatkan ke piksel gambar (uiPixelScale) agar pixel art tetap tajam.
    /// </summary>
    public class CookingMotion : MonoBehaviour
    {
        public enum Gerak { Wajan, Panci, Pisau }

        [Tooltip("Alat di Food Truck yang menggerakkan ini (dicocokkan otomatis oleh FoodTruckController).")]
        [SerializeField] private ToolType alatMasak;
        [SerializeField] private Gerak gerak;
        [Tooltip("Gambar yang digerakkan (wajan, panci, atau pisau). Kosong = objek ini sendiri.")]
        [SerializeField] private RectTransform alat;
        [Tooltip("Wadah lidah api (anak-anaknya Image). Kosong untuk pisau.")]
        [SerializeField] private RectTransform api;
        [Tooltip("Bingkai api, diputar bergantian; tiap lidah api mulai di bingkai berbeda.")]
        [SerializeField] private Sprite[] apiFrames;
        [SerializeField] private float apiFps = 10f;
        [Tooltip("Gambar uap yang naik dari masakan (Image). Kosong untuk pisau.")]
        [SerializeField] private Image uap;
        [SerializeField] private Sprite[] uapFrames;
        [SerializeField] private float uapFps = 8f;

        [Header("Gerak (dalam piksel gambar)")]
        [Tooltip("Wajan: lama satu kali sentak ke atas (detik) dan tingginya.")]
        [SerializeField] private float wajanPeriode = 0.9f;
        [SerializeField] private float wajanTinggi = 2f;
        [Tooltip("Pisau: lama satu cincangan (detik) dan tinggi angkatnya.")]
        [SerializeField] private float pisauPeriode = 0.3f;
        [SerializeField] private float pisauTinggi = 3f;

        private Vector2 rest;
        private bool restSaved, aktif;
        private float mulai;
        private Image[] lidah;

        public ToolType AlatMasak => alatMasak;

        public bool Aktif
        {
            get => aktif;
            set
            {
                if (aktif == value) return;
                aktif = value;
                mulai = Time.time;
                Terapkan();
            }
        }

        private RectTransform Alat => alat != null ? alat : (RectTransform)transform;

        private void Awake()
        {
            SimpanPosisi();
            if (api != null) lidah = api.GetComponentsInChildren<Image>(true);
            Terapkan();
        }

        private void SimpanPosisi()
        {
            if (restSaved) return;
            rest = Alat.anchoredPosition;
            restSaved = true;
        }

        private void Terapkan()
        {
            SimpanPosisi();
            if (api != null) api.gameObject.SetActive(aktif);
            if (uap != null) uap.gameObject.SetActive(aktif);
            if (!aktif) Alat.anchoredPosition = rest;
        }

        private void Update()
        {
            if (!aktif) return;
            float t = Time.time - mulai;
            float px = GameArt.Instance != null ? GameArt.Instance.uiPixelScale : 4f;
            Alat.anchoredPosition = rest + Geser(t) * px;
            AnimasiApi(t);
            if (uap != null && uapFrames != null && uapFrames.Length > 0)
                uap.sprite = uapFrames[Mathf.FloorToInt(t * uapFps) % uapFrames.Length];
        }

        // Geseran dalam piksel gambar (bilangan bulat), y ke atas.
        private Vector2 Geser(float t)
        {
            switch (gerak)
            {
                case Gerak.Wajan:
                {
                    // Sentakan ke atas tiap periode, digoyang kiri-kanan di antaranya.
                    float p = Mathf.Repeat(t, wajanPeriode) / wajanPeriode;
                    float y = p < 0.35f ? Mathf.Sin(p / 0.35f * Mathf.PI) * wajanTinggi : 0f;
                    float x = Mathf.Sin(t * 9f);
                    return new Vector2(Mathf.Round(x), Mathf.Round(y));
                }
                case Gerak.Panci:
                {
                    // Mendidih: sesekali terangkat 1 piksel tak beraturan.
                    float b = Mathf.Sin(t * 11f) + Mathf.Sin(t * 17.3f + 1f);
                    return new Vector2(0f, b > 1.1f ? 1f : 0f);
                }
                default:
                {
                    // Cincang: naik pelan, turun cepat; tiap cincangan bergeser sepanjang talenan.
                    float p = Mathf.Repeat(t, pisauPeriode) / pisauPeriode;
                    float y = p < 0.7f ? p / 0.7f : 1f - (p - 0.7f) / 0.3f;
                    int ke = Mathf.FloorToInt(t / pisauPeriode);
                    float x = Mathf.PingPong(ke, 4f) - 2f;
                    return new Vector2(Mathf.Round(x), Mathf.Round(y * pisauTinggi));
                }
            }
        }

        private void AnimasiApi(float t)
        {
            if (lidah == null || apiFrames == null || apiFrames.Length == 0) return;
            for (int i = 0; i < lidah.Length; i++)
            {
                int f = Mathf.FloorToInt(t * apiFps + i * 1.7f) % apiFrames.Length;
                lidah[i].sprite = apiFrames[(f + i) % apiFrames.Length];
            }
        }

        private void OnDisable()
        {
            if (restSaved) Alat.anchoredPosition = rest;
        }
    }
}
