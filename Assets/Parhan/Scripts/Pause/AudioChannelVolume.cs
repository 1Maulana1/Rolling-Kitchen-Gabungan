using UnityEngine;

namespace RollingKitchenParhan.Pause
{
    /// <summary>Put on an AudioSource so the BGM or SFX slider controls it.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioChannelVolume : MonoBehaviour
    {
        [SerializeField] private AudioChannel channel = AudioChannel.Sfx;

        private AudioSource source;
        private float baseVolume;

        /// <summary>Volume before the slider is applied. Set this instead of AudioSource.volume.</summary>
        public float BaseVolume
        {
            get => baseVolume;
            set
            {
                baseVolume = Mathf.Clamp01(value);
                if (source != null) Apply();
            }
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
        }

        private void OnEnable()
        {
            GameAudioSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable() => GameAudioSettings.Changed -= Apply;

        private void Apply() => source.volume = baseVolume * GameAudioSettings.Of(channel);
    }
}
