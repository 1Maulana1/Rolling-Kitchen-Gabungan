using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Global pause state. Pausing sets Time.timeScale to 0 and blocks gameplay input through
/// GameplayInputLock; resuming restores the time scale from before the pause.
/// Code that runs on unscaled time (the QTE) uses <see cref="UnscaledDeltaTime"/> so it stops too.
/// </summary>
public static class GamePause
{
    private static readonly object LockOwner = new object();
    private static float previousTimeScale = 1f;

    public static bool IsPaused { get; private set; }

    /// <summary>Time.unscaledDeltaTime, or 0 while the game is paused.</summary>
    public static float UnscaledDeltaTime => IsPaused ? 0f : Time.unscaledDeltaTime;

    public static void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        GameplayInputLock.Lock(LockOwner);
    }

    public static void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = previousTimeScale;
        GameplayInputLock.Unlock(LockOwner);
    }

    /// <summary>Leaves the pause with normal time, whatever it was before. Use before a scene change or quit.</summary>
    public static void ForceReset()
    {
        IsPaused = false;
        previousTimeScale = 1f;
        Time.timeScale = 1f;
        GameplayInputLock.Unlock(LockOwner);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        ForceReset();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) ForceReset();
    }
}

/// <summary>
/// Tracks menus that close on Escape (recipe book, food truck menu), so one Escape press
/// closes that menu instead of also opening the pause menu.
/// </summary>
public static class UIOverlayState
{
    private static readonly HashSet<object> open = new HashSet<object>();
    private static int lastClosedFrame = -1;

    /// <summary>True while a menu is open, and for the rest of the frame it closed on.</summary>
    public static bool ConsumesEscape => open.Count > 0 || lastClosedFrame == Time.frameCount;

    public static void SetOpen(object owner, bool isOpen)
    {
        if (isOpen) open.Add(owner);
        else if (open.Remove(owner)) lastClosedFrame = Time.frameCount;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        open.Clear();
        lastClosedFrame = -1;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) open.Clear();
    }
}
