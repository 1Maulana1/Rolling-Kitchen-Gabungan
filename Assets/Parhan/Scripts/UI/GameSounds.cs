using System;
using RollingKitchenParhan.Pause;
using UnityEngine;

/// <summary>
/// Shared sound settings in Assets/Resources/GameSounds.asset: menu hover, footsteps and the
/// kitchen sounds. Drag another clip in to replace a sound; each has its own volume slider
/// (changes apply right away, also in Play mode). The SFX slider in the pause menu scales them all.
/// Code plays them with e.g. <c>GameSounds.Play(s => s.coin)</c>.
/// </summary>
[CreateAssetMenu(fileName = "GameSounds", menuName = "Rolling Kitchen (Parhan)/Game Sounds")]
public class GameSounds : ScriptableObject
{
    [Serializable]
    public class Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Menu hover")]
    [Tooltip("Played when the mouse or keyboard moves onto a menu item.")]
    [SerializeField] private AudioClip hover;
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.8f;

    [Header("Footsteps")]
    [Tooltip("Clip with several steps in a row; PlayerFootsteps plays it in slices.")]
    [SerializeField] private AudioClip walkClip;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.49f;

    [Header("Kitchen: ingredients")]
    [Tooltip("Ingredient picked up from the fridge.")]
    public Sound pickUp = new Sound();
    [Tooltip("Ingredient dropped into the pan/pot.")]
    public Sound drop = new Sound();

    [Header("Kitchen: cooking (loops while the QTE runs)")]
    [Tooltip("Pan (wajan).")]
    public Sound frying = new Sound();
    [Tooltip("Pot (panci).")]
    public Sound boiling = new Sound();

    [Header("Kitchen: buttons / QTE")]
    [Tooltip("QTE hit (PERFECT / GOOD).")]
    public Sound correct = new Sound();
    [Tooltip("QTE miss, rejected ingredient, empty stock, wrong recipe, wrong customer.")]
    public Sound wrong = new Sound();
    [Tooltip("Dish finished (result popup).")]
    public Sound dishReady = new Sound();

    [Header("Kitchen: customers")]
    public Sound customerArrive = new Sound();
    [Tooltip("Customer received their dish.")]
    public Sound customerHappy = new Sound();
    [Tooltip("Customer left because they waited too long.")]
    public Sound customerAngry = new Sound();
    [Tooltip("Customer's patience bar turns red.")]
    public Sound patienceLow = new Sound();

    [Header("Money")]
    [Tooltip("Cash added.")]
    public Sound coin = new Sound();

    public AudioClip WalkClip => walkClip;
    public float FootstepVolume => footstepVolume;

    private const float MinHoverGap = 0.04f; // stops stacking when the pointer sweeps across items

    private static GameSounds settings;
    private static AudioSource oneShotSource;
    private static AudioSource loopSource;
    private static float lastHoverTime = -1f;

    public static GameSounds Settings
    {
        get
        {
            if (settings == null) settings = Resources.Load<GameSounds>("GameSounds");
            return settings;
        }
    }

    public static void PlayHover()
    {
        var s = Settings;
        if (s == null || s.hover == null) return;
        if (Time.unscaledTime - lastHoverTime < MinHoverGap) return;
        lastHoverTime = Time.unscaledTime;
        OneShotSource().PlayOneShot(s.hover, s.hoverVolume);
    }

    /// <summary>Plays one sound once, e.g. <c>GameSounds.Play(s => s.coin)</c>.</summary>
    public static void Play(Func<GameSounds, Sound> pick)
    {
        var s = Settings;
        Sound sound = s != null ? pick(s) : null;
        if (sound == null || sound.clip == null) return;
        OneShotSource().PlayOneShot(sound.clip, sound.volume);
    }

    /// <summary>Starts a looping sound (cooking). Only one loop plays at a time; it pauses with the game.</summary>
    public static void StartLoop(Func<GameSounds, Sound> pick)
    {
        var s = Settings;
        Sound sound = s != null ? pick(s) : null;
        if (sound == null || sound.clip == null) { StopLoop(); return; }
        var src = LoopSource();
        src.GetComponent<AudioChannelVolume>().BaseVolume = sound.volume;
        if (src.isPlaying && src.clip == sound.clip) return;
        src.clip = sound.clip;
        src.Play();
    }

    public static void StopLoop()
    {
        if (loopSource != null) loopSource.Stop();
    }

    private static AudioSource OneShotSource()
    {
        if (oneShotSource == null) oneShotSource = CreateSource("Game Sounds", false);
        return oneShotSource;
    }

    private static AudioSource LoopSource()
    {
        if (loopSource == null)
        {
            loopSource = CreateSource("Game Sounds (Loop)", true);
            loopSource.gameObject.AddComponent<LoopPauser>();
        }
        return loopSource;
    }

    private static AudioSource CreateSource(string name, bool loop)
    {
        var go = new GameObject(name);
        DontDestroyOnLoad(go);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = true;
        go.AddComponent<AudioChannelVolume>(); // SFX slider
        return src;
    }

    /// <summary>Pauses the cooking loop while the game is paused.</summary>
    private class LoopPauser : MonoBehaviour
    {
        private AudioSource src;
        private bool pausedByUs;

        private void Awake() => src = GetComponent<AudioSource>();

        private void Update()
        {
            if (GamePause.IsPaused && src.isPlaying) { src.Pause(); pausedByUs = true; }
            else if (!GamePause.IsPaused && pausedByUs) { src.UnPause(); pausedByUs = false; }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        settings = null;
        oneShotSource = null;
        loopSource = null;
        lastHoverTime = -1f;
    }
}
