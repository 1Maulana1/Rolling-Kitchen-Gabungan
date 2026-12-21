using UnityEngine.SceneManagement;

namespace RollingKitchen
{
    /// <summary>
    /// Daftar scene permainan (nama enum = nama file scene). Home (halaman rumah) dan City (kota)
    /// berasal dari versi Parhan di Assets/Parhan/Scenes. Tambah nilai baru hanya di akhir:
    /// pintu menyimpan nilai ini sebagai angka urutan.
    /// </summary>
    public enum GameScene { TitleScreen, Rumah, Pasar, FoodTruck, Rekap, Home, City }

    /// <summary>Utilitas statis untuk pindah scene.</summary>
    public static class SceneLoader
    {
        public static void Load(GameScene scene) => SceneManager.LoadScene(scene.ToString());

        /// <summary>
        /// Pindah scene dan munculkan pemain di PlayerSpawnPoint dengan id ini (dipakai scene versi kota).
        /// Id kosong: pemain muncul di posisi bawaan scene.
        /// </summary>
        public static void Load(GameScene scene, string spawnId)
        {
            PlayerSpawnPoint.PendingSpawnId = string.IsNullOrWhiteSpace(spawnId) ? null : spawnId.Trim();
            Load(scene);
        }

        // Versi string agar bisa dipanggil dari UnityEvent tombol: "Rumah", "Pasar", dst.
        public static void Load(string sceneName) => SceneManager.LoadScene(sceneName);
    }
}
