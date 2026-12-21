using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// City food truck ("food truck - Open"): press E to open a choice menu
///   - "Pulang"        -> confirm -> Inside-Home
///   - "Mulai Bekerja" -> confirm -> Inside-FoodTruck
/// Each choice asks for confirmation through a shared <see cref="ConfirmationModal"/>.
/// "Tidak" returns to the choice menu; Escape closes the menu.
/// </summary>
public class FoodTruckCityMenu : PlayerInteractZone2D
{
    [Serializable]
    public class Destination
    {
        public string sceneName;
        [Tooltip("PlayerSpawnPoint id in the target scene (optional).")]
        public string spawnId;
        [TextArea(2, 4)] public string confirmMessage;
    }

    [Header("Choice Menu (child panel of a Canvas, NOT the Canvas itself)")]
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private Button goHomeButton;
    [SerializeField] private Button startWorkButton;
    [Tooltip("Optional 'Batal' button that closes the menu.")]
    [SerializeField] private Button closeButton;
    [SerializeField] private KeyCode closeMenuKey = KeyCode.Escape;

    [Header("Destinations")]
    [SerializeField] private Destination goHome = new Destination
    {
        sceneName = SceneTransition.InsideHome,
        confirmMessage = "Apakah kamu yakin ingin pulang ke rumah?"
    };
    [SerializeField] private Destination startWork = new Destination
    {
        sceneName = SceneTransition.InsideFoodTruck,
        confirmMessage = "Apakah kamu yakin ingin mulai bekerja dan berjualan sekarang?"
    };

    [Header("Aturan fase (proyek gabungan)")]
    [Tooltip("Food truck hanya buka Siang-Sore dan Malam, sama seperti pintu food truck di Rumah versi lokal.")]
    [SerializeField] private bool closedInMorning = true;
    [TextArea(2, 4)]
    [SerializeField] private string closedInMorningMessage = "Food truck baru buka siang.\nPagi ini belanja bahan dulu di pasar.";

    [Header("Confirmation")]
    [SerializeField] private ConfirmationModal confirmationModal;
    [Tooltip("After 'Tidak', show the choice menu again instead of closing everything.")]
    [SerializeField] private bool returnToMenuOnCancel = true;

    [Header("Hooks (run right before the scene loads)")]
    public UnityEvent onBeforeGoHome;
    public UnityEvent onBeforeStartWork;
    [Header("Hooks (menu)")]
    public UnityEvent onMenuOpened;
    public UnityEvent onMenuClosed;

    private bool menuOpen;
    private bool awaitingConfirm;
    private int menuOpenedFrame = -1;

    protected override bool IsBusy => menuOpen || awaitingConfirm;

    protected override void Awake()
    {
        base.Awake();
        if (choicePanel != null) choicePanel.SetActive(false);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (goHomeButton != null) goHomeButton.onClick.AddListener(ChooseGoHome);
        if (startWorkButton != null) startWorkButton.onClick.AddListener(ChooseStartWork);
        if (closeButton != null) closeButton.onClick.AddListener(CloseMenu);
    }

    protected override void OnDisable()
    {
        if (goHomeButton != null) goHomeButton.onClick.RemoveListener(ChooseGoHome);
        if (startWorkButton != null) startWorkButton.onClick.RemoveListener(ChooseStartWork);
        if (closeButton != null) closeButton.onClick.RemoveListener(CloseMenu);
        CloseEverything();
        base.OnDisable();
    }

    protected override void Update()
    {
        base.Update();

        // Escape closes the choice menu, but not on the frame a confirmation popup used it.
        if (menuOpen && !awaitingConfirm && !GamePause.IsPaused && !ConfirmationModal.AnyOpen
            && Time.frameCount != ConfirmationModal.LastClosedFrame
            && Time.frameCount != menuOpenedFrame
            && ParhanInput.GetKeyDown(closeMenuKey))
        {
            CloseMenu();
        }
    }

    protected override void OnInteract() => OpenMenu();

    protected override void OnPlayerExited() => CloseEverything();

    // ------------------------------------------------------------------ menu

    public void OpenMenu()
    {
        if (menuOpen || SceneTransition.IsLoading) return;
        if (choicePanel == null || confirmationModal == null)
        {
            Debug.LogError($"{name}: assign Choice Panel and Confirmation Modal.", this);
            return;
        }

        menuOpen = true;
        UIOverlayState.SetOpen(this, true);
        menuOpenedFrame = Time.frameCount;
        choicePanel.SetActive(true);
        choicePanel.transform.SetAsLastSibling();
        UIGuard.ClearSelection();
        GameplayInputLock.Lock(this);
        RollingKitchen.AudioManager.Play(RollingKitchen.Sfx.BukaTutupMenu); // suara menu versi lokal
        onMenuOpened?.Invoke();
    }

    public void CloseMenu()
    {
        if (!menuOpen || awaitingConfirm) return;

        menuOpen = false;
        UIOverlayState.SetOpen(this, false);
        choicePanel.SetActive(false);
        GameplayInputLock.Unlock(this);
        ArmCooldown();
        RollingKitchen.AudioManager.Play(RollingKitchen.Sfx.BukaTutupMenu);
        onMenuClosed?.Invoke();
    }

    public void ChooseGoHome() => Choose(goHome, onBeforeGoHome);
    public void ChooseStartWork()
    {
        if (closedInMorning && RollingKitchenParhan.Economy.GameEconomy.Phase == RollingKitchenParhan.Economy.GamePhase.Pagi)
        {
            ShowClosedInMorning();
            return;
        }
        Choose(startWork, onBeforeStartWork);
    }

    // Pesan saja: kedua tombol kembali ke menu pilihan.
    private void ShowClosedInMorning()
    {
        if (!menuOpen || awaitingConfirm || confirmationModal == null) return;
        awaitingConfirm = true;
        choicePanel.SetActive(false);
        if (!confirmationModal.Show(closedInMorningMessage, OnConfirmCancelled, OnConfirmCancelled, "Oke", "Tutup"))
        {
            awaitingConfirm = false;
            choicePanel.SetActive(true);
        }
    }

    private void Choose(Destination destination, UnityEvent beforeLoad)
    {
        if (!menuOpen || awaitingConfirm || SceneTransition.IsLoading) return;

        if (!SceneTransition.CanLoad(destination.sceneName))
        {
            Debug.LogError($"{name}: scene '{destination.sceneName}' is empty or not in Build Settings / Scene List.", this);
            return;
        }

        awaitingConfirm = true;
        choicePanel.SetActive(false);

        bool shown = confirmationModal.Show(
            destination.confirmMessage,
            onYes: () => Travel(destination, beforeLoad),
            onNo: OnConfirmCancelled);

        if (!shown)
        {
            awaitingConfirm = false;
            choicePanel.SetActive(true);
        }
    }

    private void Travel(Destination destination, UnityEvent beforeLoad)
    {
        awaitingConfirm = false;
        beforeLoad?.Invoke();   // e.g. advance time phase, pick spawn, save state

        if (!SceneTransition.TryLoad(destination.sceneName, destination.spawnId, this))
            CloseEverything();
    }

    private void OnConfirmCancelled()
    {
        awaitingConfirm = false;
        if (returnToMenuOnCancel && PlayerInside)
        {
            choicePanel.SetActive(true);
            UIGuard.ClearSelection();
        }
        else
        {
            CloseMenu();
        }
    }

    private void CloseEverything()
    {
        if (awaitingConfirm)
        {
            awaitingConfirm = false;
            if (confirmationModal != null) confirmationModal.Dismiss();
        }
        if (menuOpen) CloseMenu();
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        UIGuard.WarnIfRootCanvas(choicePanel, "Choice Panel", this);
        SceneTransition.WarnIfNotInBuild(goHome.sceneName, this);
        SceneTransition.WarnIfNotInBuild(startWork.sceneName, this);
    }
#endif
}
