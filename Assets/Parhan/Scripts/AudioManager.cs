using RollingKitchenParhan.Pause;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Clips")]
    [SerializeField] private AudioClip foodTruckBGM;
    public AudioClip clickSfx;
    public AudioClip cookDoneSfx;

    [Header("Volume (0-1, scaled by the BGM / SFX sliders)")]
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float cookDoneVolume = 1f;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        GameAudioSettings.Changed += ApplyVolumes;
        ApplyVolumes();
    }

    private void OnDisable() => GameAudioSettings.Changed -= ApplyVolumes;

    private void Start()
    {
        PlayBGM(foodTruckBGM);
    }

    public void PlayBGM(AudioClip clip)
    {
        if (clip == null || bgmSource == null) return;
        bgmSource.clip = clip;
        bgmSource.loop = true;
        ApplyVolumes();
        bgmSource.Play();
    }

    /// <param name="volume">Per-clip volume (0-1).</param>
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, volume);
    }

    public void PlayClick() => PlaySFX(clickSfx, clickVolume);
    public void PlayCookDone() => PlaySFX(cookDoneSfx, cookDoneVolume);

    private void ApplyVolumes()
    {
        SetVolume(bgmSource, bgmVolume * GameAudioSettings.Bgm);
        SetVolume(sfxSource, GameAudioSettings.Sfx);
    }

    // A source with its own AudioChannelVolume already gets the slider; only give it the base volume.
    private void SetVolume(AudioSource source, float value)
    {
        if (source == null) return;
        if (source.TryGetComponent(out AudioChannelVolume channel))
            channel.BaseVolume = source == bgmSource ? bgmVolume : 1f;
        else
            source.volume = value;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying) ApplyVolumes(); // drag the sliders while the game runs
    }
#endif
}
