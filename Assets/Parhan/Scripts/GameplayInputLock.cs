using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Shared "is gameplay input blocked?" flag. Any system (popups, dialogs, pause menu)
/// can lock it with itself as the owner; input stays blocked until every owner unlocks.
/// Cleared automatically whenever a new scene is loaded in Single mode.
/// </summary>
public static class GameplayInputLock
{
    private static readonly HashSet<object> owners = new HashSet<object>();

    // Proyek gabungan: panel versi lokal (buku resep, dialog, menu jeda) memakai GameInput.Locked;
    // pemain dan zona interaksi versi kota ikut berhenti saat panel itu terbuka.
    public static bool IsLocked => owners.Count > 0 || RollingKitchen.GameInput.Locked;

    public static void Lock(object owner)
    {
        if (owner != null) owners.Add(owner);
    }

    public static void Unlock(object owner)
    {
        if (owner != null) owners.Remove(owner);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        owners.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) owners.Clear();
    }
}
