using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Plays the shared hover sound (see <see cref="GameSounds"/>) when the pointer enters this
/// element or the keyboard/controller selects it. Put it on any menu Button.
/// </summary>
public class UiHoverSound : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler
{
    private Selectable selectable;
    private bool pointerInside;

    private void Awake() => selectable = GetComponent<Selectable>();

    private void OnDisable() => pointerInside = false;

    private bool Usable => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        if (Usable) GameSounds.PlayHover();
    }

    public void OnPointerExit(PointerEventData eventData) => pointerInside = false;

    public void OnSelect(BaseEventData eventData)
    {
        // Clicking also selects; the hover already played, so only sound for keyboard/controller.
        if (Usable && !pointerInside) GameSounds.PlayHover();
    }

    /// <summary>Adds the hover sound to each button that does not have it yet.</summary>
    public static void AddTo(params Selectable[] targets)
    {
        foreach (var t in targets)
            if (t != null && !t.TryGetComponent(out UiHoverSound _)) t.gameObject.AddComponent<UiHoverSound>();
    }
}
