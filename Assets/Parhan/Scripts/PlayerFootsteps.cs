using RollingKitchenParhan.Pause;
using UnityEngine;

/// <summary>
/// Footstep audio for the player. The walk clip (Jalan.wav) holds several steps in a row;
/// it is cut into short slices and one random slice plays per step while the player moves.
/// Clip and volume come from Assets/Resources/GameSounds.asset (Footsteps).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("Clip slicing")]
    [Tooltip("How many steps the clip contains.")]
    [SerializeField] private int stepCount = 6;
    [Tooltip("Seconds between the start of each step inside the clip.")]
    [SerializeField] private float stepSpacingInClip = 0.5f;
    [Tooltip("How much of each step to play (seconds).")]
    [SerializeField] private float sliceLength = 0.2f;

    [Header("Playback")]
    [Tooltip("Seconds between steps while walking.")]
    [SerializeField] private float stepInterval = 0.32f;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);
    [SerializeField] private float minSpeed = 0.1f;

    private Rigidbody2D rb;
    private AudioSource source;
    private AudioChannelVolume channel;
    private AudioClip walkClip;
    private float timer;
    private int lastSlice = -1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        var sounds = GameSounds.Settings;
        walkClip = sounds != null && sounds.WalkClip != null ? sounds.WalkClip : Resources.Load<AudioClip>("Audio/Jalan");

        var go = new GameObject("Footsteps Audio");
        go.transform.SetParent(transform, false);
        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = sounds != null ? sounds.FootstepVolume : 0.49f;
        source.clip = walkClip;
        channel = go.AddComponent<AudioChannelVolume>(); // follows the SFX slider

        if (walkClip != null) walkClip.LoadAudioData();
    }

    private void Update()
    {
        if (walkClip == null) return;

        bool walking = !GameplayInputLock.IsLocked && rb.linearVelocity.sqrMagnitude > minSpeed * minSpeed;
        if (!walking)
        {
            timer = 0f; // next press steps immediately
            return;
        }

        timer -= Time.deltaTime;
        if (timer <= 0f && Time.timeScale > 0f)
        {
            PlayStep();
            timer = stepInterval;
        }
    }

    private void PlayStep()
    {
        int count = Mathf.Max(1, stepCount);
        int slice = Random.Range(0, count);
        if (count > 1 && slice == lastSlice) slice = (slice + 1) % count;
        lastSlice = slice;

        float start = Mathf.Min(slice * stepSpacingInClip, Mathf.Max(0f, walkClip.length - sliceLength));

        var sounds = GameSounds.Settings;
        if (sounds != null) channel.BaseVolume = sounds.FootstepVolume; // live while tweaking

        source.Stop();
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.time = start;
        double now = AudioSettings.dspTime;
        source.PlayScheduled(now);
        source.SetScheduledEndTime(now + sliceLength / source.pitch);
    }
}
