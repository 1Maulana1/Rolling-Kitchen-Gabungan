using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Small UI safety helpers shared by menus and popups.</summary>
public static class UIGuard
{
    /// <summary>Creates an EventSystem if the scene has none, so UI buttons always receive clicks.</summary>
    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;

        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
        Debug.LogWarning("UIGuard: no EventSystem found in the scene, created one. Add one to the scene to silence this.");
    }

    /// <summary>Clears the selected UI element so Enter/Space don't also "click" a highlighted button.</summary>
    public static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

#if UNITY_EDITOR
    /// <summary>Warns when a root Canvas is assigned where a child panel is expected.</summary>
    public static void WarnIfRootCanvas(GameObject go, string field, Object context)
    {
        if (go != null && go.GetComponent<Canvas>() != null && go.transform.parent == null)
            Debug.LogWarning($"{context.name}: '{field}' is a root Canvas. Assign a child panel instead, " +
                             "otherwise hiding it hides the whole UI.", context);
    }
#endif
}
