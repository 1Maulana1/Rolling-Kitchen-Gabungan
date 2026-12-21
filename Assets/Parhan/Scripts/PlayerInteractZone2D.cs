using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base class for "walk into a 2D trigger, see a prompt, press E" interactions.
/// Handles the Player check, the prompt (shown only while usable), the interact key / button,
/// and a short cooldown against spam. Subclasses implement <see cref="OnInteract"/>.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public abstract class PlayerInteractZone2D : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private string playerTag = "Player";

    [Header("Interact Prompt (child of a Canvas, NOT the Canvas itself)")]
    [SerializeField] private GameObject interactPrompt;
    [Tooltip("Optional: clicking this button does the same as pressing the interact key.")]
    [SerializeField] private Button interactButton;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [Tooltip("Move the prompt above the Player's head (Screen Space - Overlay canvas).")]
    [SerializeField] private bool promptFollowsPlayer = true;
    [SerializeField] private Vector2 promptOffset = new Vector2(0.5f, 1.0f);
    [Tooltip("Camera that renders the Player. Defaults to Camera.main.")]
    [SerializeField] private Camera worldCamera;
    [Tooltip("Seconds before the zone can be used again after a menu/popup closes.")]
    [SerializeField] private float interactCooldown = 0.25f;

    protected bool PlayerInside { get; private set; }
    protected Transform PlayerTransform { get; private set; }

    /// <summary>True while this zone's own menu or popup is open.</summary>
    protected abstract bool IsBusy { get; }

    /// <summary>Called once per accepted interaction (key or button).</summary>
    protected abstract void OnInteract();

    /// <summary>Called when the Player leaves the trigger. Close any open UI here.</summary>
    protected virtual void OnPlayerExited() { }

    private RectTransform promptRect;
    private float nextInteractTime;

    protected virtual void Awake()
    {
        if (interactPrompt != null)
        {
            promptRect = interactPrompt.GetComponent<RectTransform>();
            interactPrompt.SetActive(false);
        }

        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogWarning($"{name}: the Collider2D must have 'Is Trigger' enabled.", this);
    }

    protected virtual void Start()
    {
        if (worldCamera == null) worldCamera = Camera.main;
        UIGuard.EnsureEventSystem();
    }

    protected virtual void OnEnable()
    {
        if (interactButton != null) interactButton.onClick.AddListener(TryInteract);
    }

    protected virtual void OnDisable()
    {
        if (interactButton != null) interactButton.onClick.RemoveListener(TryInteract);
        SetPromptVisible(false);
        PlayerInside = false;
    }

    protected virtual void Update()
    {
        if (SceneTransition.IsLoading) return;

        bool usable = PlayerInside && !IsBusy && !GameplayInputLock.IsLocked;
        SetPromptVisible(usable);
        if (!usable) return;

        UpdatePromptPosition();
        if (ParhanInput.GetKeyDown(interactKey)) TryInteract();
    }

    /// <summary>Starts the interaction. Also hooked to the optional interact button.</summary>
    public void TryInteract()
    {
        if (!PlayerInside || IsBusy || GameplayInputLock.IsLocked || SceneTransition.IsLoading) return;
        if (Time.unscaledTime < nextInteractTime) return;

        ArmCooldown();
        SetPromptVisible(false);
        OnInteract();
    }

    /// <summary>Blocks re-opening for <c>interactCooldown</c> seconds.</summary>
    protected void ArmCooldown() => nextInteractTime = Time.unscaledTime + interactCooldown;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (SceneTransition.IsLoading || !IsPlayer(other)) return;
        PlayerTransform = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        PlayerInside = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (SceneTransition.IsLoading || !IsPlayer(other)) return;
        PlayerInside = false;
        SetPromptVisible(false);
        OnPlayerExited();
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other.CompareTag(playerTag)) return true;
        return other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag);
    }

    private void SetPromptVisible(bool visible)
    {
        if (interactPrompt != null && interactPrompt.activeSelf != visible) interactPrompt.SetActive(visible);
    }

    private void UpdatePromptPosition()
    {
        if (!promptFollowsPlayer || promptRect == null || PlayerTransform == null) return;
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return;

        Vector3 world = PlayerTransform.position + new Vector3(promptOffset.x, promptOffset.y, 0f);
        promptRect.position = worldCamera.WorldToScreenPoint(world);
    }

#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        UIGuard.WarnIfRootCanvas(interactPrompt, "Interact Prompt", this);
    }
#endif
}
