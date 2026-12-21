using UnityEngine;

namespace RollingKitchen
{
    /// <summary>
    /// Kalimat petunjuk di atas layar (tutorial hari 1-2) dan peringatan bahan basi.
    /// Ada di objek akar prefab Resources/UI/SceneGuide; edit di sana.
    /// </summary>
    public class PanduanTeks : MonoBehaviour
    {
        [Header("Peringatan bahan basi (Rumah, pagi)")]
        [Tooltip("{0} = daftar bahan.")]
        [TextArea(1, 3)] public string basiPagiIni = "Basi dan dibuang pagi ini: {0}.";
        [Tooltip("{0} = daftar bahan.")]
        [TextArea(1, 3)] public string besokBasi = "Pakai hari ini, besok basi: {0}.";
        [Tooltip("Satu bahan di daftar. {0} = nama, {1} = jumlah.")]
        public string bahanDanJumlah = "{0} x{1}";

        [Header("Tutorial (hari 1-2)")]
        [TextArea(2, 4)] public string pasar =
            "Dekati lapak dan tekan E untuk belanja. Toko Alat ada di ruko kanan atas. Klik \"Selesai Belanja\" untuk kembali ke kota.";
        [TextArea(2, 4)] public string foodTruck =
            "Seret bahan ke alat > tekan huruf QTE > seret alat ke wadah > seret hidangan ke pelanggan. Kain ke alat kotor. (Klik juga bisa.)";
        [TextArea(2, 4)] public string rumahPagi =
            "Pagi: keluar lewat pintu KIRI, bawa food truck ke kota, lalu belanja di lapak pasar. Papan target dan buku resep ada di ruang tamu.";
        [TextArea(2, 4)] public string rumahSiangSore =
            "Siang/Sore: pintu KANAN ke food truck, lalu di kota pilih Mulai Bekerja. Kompor di dapur untuk eksperimen resep spesial.";
        [TextArea(2, 4)] public string rumahMalam =
            "Malam: pintu KANAN ke food truck, lalu di kota pilih Mulai Bekerja untuk servis utama. Setelahnya hari ditutup dan disimpan.";

        [Header("Tutorial dunia kota (scene versi Parhan)")]
        [TextArea(2, 4)] public string halaman =
            "Halaman rumah: masuk lewat pintu rumah, atau dekati food truck dan tekan E untuk pergi ke kota. B: buku resep.";
        [TextArea(2, 4)] public string kotaPagi =
            "Kota (pagi): lapak pasar ada di bawah, dekati dan tekan E untuk belanja. Food truck baru buka siang. B: buku resep.";
        [TextArea(2, 4)] public string kotaSiang =
            "Kota (siang): dekati food truck dan tekan E. Mulai Bekerja untuk berjualan, atau Pulang untuk eksperimen resep di dapur rumah. B: buku resep.";
        [TextArea(2, 4)] public string kotaBuka =
            "Kota: dekati food truck dan tekan E. Mulai Bekerja untuk berjualan, atau Pulang ke rumah. B: buku resep.";
    }
}
