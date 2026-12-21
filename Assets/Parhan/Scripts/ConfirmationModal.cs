using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Reusable Yes/No confirmation dialog. Put one on a popup panel (a child of a Canvas,
/// not the Canvas itself) and call <see cref="Show"/> from any script:
///
///     modal.Show("Apakah kamu yakin?", onYes: () => ..., onNo: () => ...);
///
/// Handles: Ya/Tidak buttons, Enter (confirm) / Escape (cancel), double-click protection,
/// blocking player movement while open, and optional Time.timeScale pause.
/// Works with legacy UI Text and/or TextMeshPro labels (assign whichever you use).
/// </summary>
[DisallowMultipleComponent]
public class ConfirmationModal : MonoBehaviour
{
    [Header("UI (child panel of a Canvas, NOT the Canvas itself)")]
    [Tooltip("The object shown/hidden. Defaults to this GameObject.")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Message label (assign one)")]
    [SerializeField] private Text messageText;
    [SerializeField] private TMP_Text messageTMP;

    [Header("Button labels (optional, for per-call overrides)")]
    [SerializeField] private Text yesLabelText;
    [SerializeField] private TMP_Text yesLabelTMP;
    [SerializeField] private Text noLabelText;
    [SerializeField] private TMP_Text noLabelTMP;
    [SerializeField] private string defaultYesLabel = "Ya";
    [SerializeField] private string defaultNoLabel = "Tidak";

    [Header("Keyboard")]
    [SerializeField] private KeyCode[] confirmKeys = { KeyCode.Return, KeyCode.KeypadEnter };
    [SerializeField] private KeyCode cancelKey = KeyCode.Escape;

    [Header("Behaviour")]
    [Tooltip("Block player movement / interact keys while the dialog is open.")]
    [SerializeField] private bool lockGameplayInput = true;
    [Tooltip("Set Time.timeScale = 0 while open (useful during cooking/service). Restored on close.")]
    [SerializeField] private bool pauseTimeWhileOpen = false;

    [Header("Sound (optional: Colour + Shape + Sound rule)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip openSfx;
    [SerializeField, Range(0f, 1f)] private float openVolume = 1f;
    [SerializeField] private AudioClip confirmSfx;
    [SerializeField, Range(0f, 1f)] private float confirmVolume = 1f;
    [SerializeField] private AudioClip cancelSfx;
    [SerializeField, Range(0f, 1f)] private float cancelVolume = 1f;

    [Header("Events")]
    public UnityEvent onOpened;
    public UnityEvent onClosed;

    /// <summary>Number of confirmation dialogs currently open in the game.</summary>
    public static int OpenCount { get; private set; }
    public static bool AnyOpen => OpenCount > 0;
    /// <summary>Frame a dialog last closed on; lets other UI ignore the same Escape press.</summary>
    public static int LastClosedFrame { get; private set; } = -1;

    public bool IsOpen { get; private set; }

    private Action pendingYes;
    private Action pendingNo;
    private int openedFrame = -1;
    private float timeScaleBeforeOpen = 1f;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OpenCount = 0;
        LastClosedFrame = -1;
    }

    private void Init()
    {
        if (initialized) return;
        initialized = true;
        if (panelRoot == null) panelRoot = gameObject;
        if (yesButton != null) yesButton.onClick.AddListener(Confirm);
        if (noButton != null) noButton.onClick.AddListener(Cancel);
    }

    void Awake()
    {
        Init();
        if (!IsOpen) panelRoot.SetActive(false);
    }

    void OnDisable()
    {
        // Covers scene unload / panel disabled from elsewhere: never leave input locked or time paused.
        if (IsOpen) Close();
    }

    void OnDestroy()
    {
        if (yesButton != null) yesButton.onClick.RemoveListener(Confirm);
        if (noButton != null) noButton.onClick.RemoveListener(Cancel);
    }

    /// <summary>
    /// Opens the dialog. Returns false if it is already open or a scene is loading.
    /// Exactly one of <paramref name="onYes"/> / <paramref name="onNo"/> runs, once.
    /// </summary>
    public bool Show(string message, Action onYes, Action onNo = null, string yesLabel = null, string noLabel = null)
    {
        Init();
        if (IsOpen || SceneTransition.IsLoading) return false;

        pendingYes = onYes;
        pendingNo = onNo;

        SetLabel(messageText, messageTMP, message);
        SetLabel(yesLabelText, yesLabelTMP, string.IsNullOrEmpty(yesLabel) ? defaultYesLabel : yesLabel);
        SetLabel(noLabelText, noLabelTMP, string.IsNullOrEmpty(noLabel) ? defaultNoLabel : noLabel);
        if (yesButton != null) yesButton.interactable = true;
        if (noButton != null) noButton.interactable = true;

        IsOpen = true;
        OpenCount++;
        openedFrame = Time.frameCount;

        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling();   // draw above other UI

        UIGuard.EnsureEventSystem();
        UIGuard.ClearSelection();

        if (lockGameplayInput) GameplayInputLock.Lock(this);
        if (pauseTimeWhileOpen)
        {
            timeScaleBeforeOpen = Time.timeScale;
            Time.timeScale = 0f;
        }

        PlaySfx(openSfx, openVolume, RollingKitchen.Sfx.BukaTutupMenu);
        onOpened?.Invoke();
        return true;
    }

    /// <summary>"Ya": closes the dialog, then runs the onYes callback.</summary>
    public void Confirm() => Resolve(true);

    /// <summary>"Tidak": closes the dialog, then runs the onNo callback.</summary>
    public void Cancel() => Resolve(false);

    /// <summary>Closes the dialog without running either callback (e.g. the player walked away).</summary>
    public void Dismiss()
    {
        if (IsOpen) Close();
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;   // ignore the key press that opened it

        if (ParhanInput.GetKeyDown(cancelKey)) { Cancel(); return; }
        foreach (KeyCode key in confirmKeys)
        {
            if (ParhanInput.GetKeyDown(key)) { Confirm(); return; }
        }
    }

    private void Resolve(bool yes)
    {
        if (!IsOpen || SceneTransition.IsLoading) return;   // second click / key is ignored

        Action callback = yes ? pendingYes : pendingNo;
        PlaySfx(yes ? confirmSfx : cancelSfx, yes ? confirmVolume : cancelVolume, yes ? RollingKitchen.Sfx.Klik : RollingKitchen.Sfx.BukaTutupMenu);
        Close();
        callback?.Invoke();
    }

    private void Close()
    {
        IsOpen = false;
        OpenCount = Mathf.Max(0, OpenCount - 1);
        LastClosedFrame = Time.frameCount;
        pendingYes = null;
        pendingNo = null;

        if (lockGameplayInput) GameplayInputLock.Unlock(this);
        if (pauseTimeWhileOpen) Time.timeScale = timeScaleBeforeOpen;

        if (panelRoot != null) panelRoot.SetActive(false);
        onClosed?.Invoke();
    }

    // Proyek gabungan: tanpa klip sendiri, pakai suara menu versi lokal (ikut volume Efek di Options).
    private void PlaySfx(AudioClip clip, float volume, RollingKitchen.Sfx fallback)
    {
        if (sfxSource != null && sfxSource.isActiveAndEnabled && clip != null) sfxSource.PlayOneShot(clip, volume);
        else RollingKitchen.AudioManager.Play(fallback);
    }

    private static void SetLabel(Text legacy, TMP_Text tmp, string value)
    {
        if (legacy != null) legacy.text = value;
        if (tmp != null) tmp.text = value;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        UIGuard.WarnIfRootCanvas(panelRoot != null ? panelRoot : gameObject, "Panel Root", this);
    }
#endif
}
