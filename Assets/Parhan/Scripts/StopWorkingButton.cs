using RollingKitchenParhan.Economy;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// "Berhenti Bekerja" button (Inside-FoodTruck). Click -> confirmation popup -> Daily Recap -> Inside-Home.
/// Put it on the UI Button itself; anchor that button to the top-right corner of the Canvas.
/// </summary>
[RequireComponent(typeof(Button))]
public class StopWorkingButton : MonoBehaviour
{
    [SerializeField] private ConfirmationModal confirmationModal;
    [SerializeField] private string targetScene = SceneTransition.InsideHome;
    [Tooltip("PlayerSpawnPoint id in the target scene (optional).")]
    [SerializeField] private string spawnId = "";
    [TextArea(2, 4)]
    [SerializeField] private string confirmMessage = "Berhenti bekerja dan pulang ke rumah sekarang?";

    [Header("Daily Recap")]
    [Tooltip("On: confirming closes the day (GameEconomy.EndDay), shows the Recap panel, and loads the target scene after \"Lanjut\".")]
    [SerializeField] private bool endDayAndShowRecap = true;
    [Tooltip("Optional. Empty = found automatically in the scene.")]
    [SerializeField] private DayLoopActions dayLoop;

    [Header("Hooks (run right before the day ends / the scene loads)")]
    [Tooltip("Extra actions to run when the player confirms.")]
    public UnityEvent onBeforeStopWork;

    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        if (endDayAndShowRecap && dayLoop == null)
            dayLoop = FindAnyObjectByType<DayLoopActions>();
    }

    void Start() => UIGuard.EnsureEventSystem();

    void OnEnable() => button.onClick.AddListener(RequestStopWork);

    void OnDisable() => button.onClick.RemoveListener(RequestStopWork);

    /// <summary>Opens the confirmation popup. Also callable from other scripts.</summary>
    public void RequestStopWork()
    {
        if (SceneTransition.IsLoading) return;
        if (confirmationModal == null)
        {
            Debug.LogError($"{name}: assign the Confirmation Modal.", this);
            return;
        }
        if (confirmationModal.IsOpen) return;

        if (!SceneTransition.CanLoad(targetScene))
        {
            Debug.LogError($"{name}: scene '{targetScene}' is empty or not in Build Settings / Scene List.", this);
            return;
        }

        confirmationModal.Show(confirmMessage, onYes: StopWork);
    }

    private void StopWork()
    {
        onBeforeStopWork?.Invoke();
        if (endDayAndShowRecap && dayLoop != null)
        {
            // Recap first; the scene loads when the player presses "Lanjut" (or Main Menu if the game is over).
            dayLoop.EndDayAndShowRecapThen(LoadTarget);
            return;
        }
        if (endDayAndShowRecap)
            Debug.LogWarning($"{name}: no DayLoopActions in the scene, the day was not closed and no Recap is shown.", this);
        LoadTarget();
    }

    private void LoadTarget() => SceneTransition.TryLoad(targetScene, spawnId, this);

#if UNITY_EDITOR
    void OnValidate() => SceneTransition.WarnIfNotInBuild(targetScene, this);
#endif
}
