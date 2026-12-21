using System;
using UnityEngine;

namespace RollingKitchenParhan.Pause
{
    public enum AudioChannel { Bgm, Sfx }

    /// <summary>
    /// Master / BGM / SFX volumes (0-1). BGM and SFX reach an AudioSource through an
    /// <see cref="AudioChannelVolume"/> on it.
    ///
    /// Proyek gabungan: BGM dan SFX memakai volume Musik dan Efek dari Options versi lokal
    /// (RollingKitchen.GameSettings), jadi satu slider mengatur suara di semua scene.
    /// Master tidak dipakai lagi (selalu 1) supaya nilai lama yang tersimpan tidak
    /// diam-diam mengecilkan seluruh suara game.
    /// </summary>
    public static class GameAudioSettings
    {
        public static event Action Changed;

        public static float Master { get => 1f; set { } }

        public static float Bgm
        {
            get => RollingKitchen.GameSettings.BgmVolume;
            set => RollingKitchen.GameSettings.BgmVolume = value; // VolumeChanged -> Changed
        }

        public static float Sfx
        {
            get => RollingKitchen.GameSettings.SfxVolume;
            set => RollingKitchen.GameSettings.SfxVolume = value;
        }

        public static float Of(AudioChannel channel) => channel == AudioChannel.Bgm ? Bgm : Sfx;

        private static void Forward() => Changed?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookLocalSettings()
        {
            RollingKitchen.GameSettings.VolumeChanged -= Forward;
            RollingKitchen.GameSettings.VolumeChanged += Forward;
        }
    }
}
