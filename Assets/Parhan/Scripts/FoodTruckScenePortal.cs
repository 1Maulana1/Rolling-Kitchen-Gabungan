using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Single-destination food truck portal with a confirmation popup.
/// Used by "food truck - Closed" in Home (-> City). Press E, confirm "Ya", travel.
/// For the City truck's two-option menu see <see cref="FoodTruckCityMenu"/>.
/// </summary>
[DisallowMultipleComponent]
public class FoodTruckScenePortal : PlayerInteractZone2D
{
    [Header("Destination")]
    [SerializeField] private string targetScene = SceneTransition.City;
    [Tooltip("PlayerSpawnPoint id in the target scene (optional).")]
    [SerializeField] private string arrivalSpawnId = "CityFoodTruck";

    [Header("Confirmation")]
    [SerializeField] private ConfirmationModal confirmationModal;
    [TextArea(2, 4)]
    [SerializeField] private string confirmMessage = "Apakah kamu yakin ingin membawa food truck ke kota?";

    [Header("Hooks (run right before the scene loads)")]
    public UnityEvent onBeforeTravel;

    private bool awaitingConfirm;

    public string TargetScene => targetScene;

    protected override bool IsBusy => awaitingConfirm;

    protected override void OnInteract()
    {
        if (confirmationModal == null)
        {
            Debug.LogError($"{name}: assign the Confirmation Modal.", this);
            return;
        }
        if (!SceneTransition.CanLoad(targetScene))
        {
            Debug.LogError($"{name}: scene '{targetScene}' is empty or not in Build Settings / Scene List.", this);
            return;
        }

        awaitingConfirm = confirmationModal.Show(confirmMessage, onYes: Travel, onNo: OnCancelled);
    }

    private void Travel()
    {
        awaitingConfirm = false;
        onBeforeTravel?.Invoke();
        SceneTransition.TryLoad(targetScene, arrivalSpawnId, this);
    }

    private void OnCancelled()
    {
        awaitingConfirm = false;
        ArmCooldown();
    }

    protected override void OnPlayerExited()
    {
        if (!awaitingConfirm) return;
        awaitingConfirm = false;
        confirmationModal.Dismiss();
    }

    protected override void OnDisable()
    {
        OnPlayerExited();
        base.OnDisable();
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        SceneTransition.WarnIfNotInBuild(targetScene, this);
    }
#endif
}
