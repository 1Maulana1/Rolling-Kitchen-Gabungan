using System;
using UnityEngine;

namespace RollingKitchenParhan.Pause
{
    public enum AudioChannel { Bgm, Sfx }

    /// <summary>
    /// Master / BGM / SFX volumes (0-1), saved in PlayerPrefs. Master drives AudioListener.volume.
    /// BGM and SFX reach an AudioSource through an <see cref="AudioChannelVolume"/> on it.
    /// </summary>
    public static class GameAudioSettings
    {
        private const string MasterKey = "audio.master", BgmKey = "audio.bgm", SfxKey = "audio.sfx";

        public static event Action Changed;

        public static float Master { get => Get(MasterKey); set => Set(MasterKey, value); }
        public static float Bgm { get => Get(BgmKey); set => Set(BgmKey, value); }
        public static float Sfx { get => Get(SfxKey); set => Set(SfxKey, value); }

        public static float Of(AudioChannel channel) => channel == AudioChannel.Bgm ? Bgm : Sfx;

        private static float Get(string key) => PlayerPrefs.GetFloat(key, 1f);

        private static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            AudioListener.volume = Master;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved() => AudioListener.volume = Master;
    }
}
