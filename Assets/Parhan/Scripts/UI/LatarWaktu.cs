using System;
using RollingKitchenParhan.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.UI
{
    /// <summary>
    /// Pemandangan jendela/langit yang berganti mengikuti jam (pagi, siang, sore, malam).
    /// Otomatis sinkron dengan GameEconomy.Phase dan bisa di-preview lewat slider Jam di Inspector.
    /// </summary>
    [ExecuteAlways]
    public class LatarWaktu : MonoBehaviour
    {
        [Serializable]
        public class Waktu
        {
            public string nama;
            [Tooltip("Jam mulai (0-24). Zona transisi dimulai di jam ini.")]
            [Range(0f, 24f)] public float jamMulai;
            [Tooltip("Gambar untuk waktu ini. Kosong = latar asli di belakangnya yang terlihat.")]
            public Sprite gambar;
        }

        [Tooltip("Urutkan dari jam paling awal.")]
        public Waktu[] daftar =
        {
            new Waktu { nama = "Pagi", jamMulai = 5f },
            new Waktu { nama = "Siang", jamMulai = 10f },
            new Waktu { nama = "Sore", jamMulai = 15f },
            new Waktu { nama = "Malam", jamMulai = 18f },
        };

        [Tooltip("Lama zona transisi (jam). 0 = langsung berganti tanpa memudar.")]
        [Min(0f)] public float zonaTransisi = 1.5f;

        [Tooltip("Jam sekarang (0-24). Ubah di Inspector untuk preview tanpa Play.")]
        [Range(0f, 24f)] public float jam = 7f;

        [SerializeField] private Image bawah;
        [SerializeField] private Image atas;

        private float appliedJam = -1f;

        public float Jam
        {
            get => jam;
            set { jam = Mathf.Repeat(value, 24f); Terapkan(); }
        }

        public string NamaSekarang => daftar != null && daftar.Length > 0 ? daftar[IndexAt(jam)].nama : "";

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                GameEconomy.PhaseChanged += SyncWithPhase;
                SyncWithPhase(GameEconomy.Phase);
            }
            else
            {
                Terapkan();
            }
        }

        private void OnDisable()
        {
            if (Application.isPlaying)
                GameEconomy.PhaseChanged -= SyncWithPhase;
        }

        private void OnValidate() => appliedJam = -1f;

        private void Update()
        {
            if (!Mathf.Approximately(appliedJam, jam)) Terapkan();
        }

        /// <summary>Menyesuaikan jam visual dengan fase aktif di GameEconomy.</summary>
        public void SyncWithPhase(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.Pagi: Jam = 7f; break;
                case GamePhase.SiangSore: Jam = 14f; break;
                case GamePhase.Malam: Jam = 20f; break;
            }
        }

        /// <summary>Klik kanan komponen di Inspector -> Buat Lapisan untuk membuat Image Bawah & Atas otomatis.</summary>
        [ContextMenu("Buat Lapisan")]
        public void BuatLapisan()
        {
            if (bawah == null) bawah = Lapisan("Gambar Bawah");
            if (atas == null) atas = Lapisan("Gambar Atas");
            atas.transform.SetAsLastSibling();
            Terapkan();
        }

        private Image Lapisan(string layerName)
        {
            var go = new GameObject(layerName, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        private int IndexAt(float hour)
        {
            int idx = daftar.Length - 1;
            for (int i = 0; i < daftar.Length; i++)
                if (daftar[i] != null && daftar[i].jamMulai <= hour) idx = i;
            return idx;
        }

        public void Terapkan()
        {
            appliedJam = jam;
            if (bawah == null || atas == null || daftar == null || daftar.Length == 0) return;

            int now = IndexAt(jam);
            int prev = (now - 1 + daftar.Length) % daftar.Length;

            float sejak = jam - daftar[now].jamMulai;
            if (sejak < 0f) sejak += 24f;
            float t = zonaTransisi <= 0f ? 1f : Mathf.Clamp01(sejak / zonaTransisi);

            Sprite lama = daftar[prev] != null ? daftar[prev].gambar : null;
            Sprite baru = daftar[now] != null ? daftar[now].gambar : null;
            if (baru != null)
            {
                Set(bawah, lama, t < 1f ? 1f : 0f);
                Set(atas, baru, t);
            }
            else
            {
                Set(bawah, lama, 1f - t);
                Set(atas, null, 0f);
            }
        }

        private static void Set(Image img, Sprite sprite, float alpha)
        {
            img.sprite = sprite;
            img.enabled = sprite != null && alpha > 0.001f;
            var c = img.color;
            c.a = alpha;
            img.color = c;
        }
    }
}