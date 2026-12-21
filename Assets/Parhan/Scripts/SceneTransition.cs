using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Single entry point for gameplay scene changes.
///  - refuses empty names or scenes missing from Build Settings / Scene List
///  - blocks double loads (spam clicks, two triggers in one frame)
///  - resets Time.timeScale to 1 before loading
///  - passes an optional PlayerSpawnPoint id to the next scene
/// </summary>
public static class SceneTransition
{
    public const string City = "City";
    public const string Home = "Home";
    public const string InsideHome = "Inside-Home";
    public const string InsideFoodTruck = "Inside-FoodTruck";
    /// <summary>Home kitchen cooking view (experiment mode), entered from the stove in Inside-Home.</summary>
    public const string KitchenPov = "Kitchen-POV";

    /// <summary>True from the moment a load is requested until the new scene has loaded.</summary>
    public static bool IsLoading { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        IsLoading = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => IsLoading = false;

    /// <summary>Runtime check: the name is non-empty and the scene is in the build.</summary>
    public static bool CanLoad(string sceneName)
    {
        return !string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName.Trim());
    }

    /// <summary>
    /// Loads <paramref name="sceneName"/> (Single mode). Returns false and logs an error
    /// if it is already loading or the scene is not in the build.
    /// </summary>
    public static bool TryLoad(string sceneName, string spawnId = null, Object context = null)
    {
        if (IsLoading) return false;

        if (!CanLoad(sceneName))
        {
            Debug.LogError($"SceneTransition: scene '{sceneName}' is empty or not in Build Settings / Scene List.", context);
            return false;
        }

        IsLoading = true;
        PlayerSpawnPoint.PendingSpawnId = string.IsNullOrWhiteSpace(spawnId) ? null : spawnId.Trim();
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName.Trim());
        return true;
    }

#if UNITY_EDITOR
    /// <summary>Editor-only check against the Build Settings list (works outside Play mode).</summary>
    public static bool IsInBuildSettings(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName)) return false;
        foreach (var s in UnityEditor.EditorBuildSettings.scenes)
        {
            if (s.enabled && System.IO.Path.GetFileNameWithoutExtension(s.path) == sceneName.Trim()) return true;
        }
        return false;
    }

    /// <summary>Call from OnValidate to warn about scenes that would fail to load.</summary>
    public static void WarnIfNotInBuild(string sceneName, Object context)
    {
        if (!IsInBuildSettings(sceneName))
            Debug.LogWarning($"{(context != null ? context.name : "Scene transition")}: scene '{sceneName}' is not enabled in Build Settings / Scene List.", context);
    }
#endif
}
