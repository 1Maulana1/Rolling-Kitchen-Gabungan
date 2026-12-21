using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

// Pasang pada objek yang punya Collider2D (Is Trigger = true), misal pintu rumah / food truck.
public class BuildingInteract : MonoBehaviour
{
    [Header("Popup UI")]
    [SerializeField] private GameObject popupE;        // Objek UI popup (misal "Interact" / tombol "E")
    [SerializeField] private RectTransform popupRect;  // RectTransform dari popupE (auto-isi jika kosong)
    [SerializeField] private Button tombolPopup;       // Opsional: jika popup berupa UI Button

    [Header("Posisi di Atas Kepala Karakter")]
    [SerializeField] private Transform targetPlayer;   // Opsional: auto-cari by Tag "Player"
    [SerializeField] private float offsetX = 0.5f;     // Geser horizontal dari posisi karakter
    [SerializeField] private float offsetY = 1.0f;     // Jarak ke atas dari posisi karakter
    [FormerlySerializedAs("uiCamera")]
    [SerializeField] private Camera worldCamera;       // Kamera yang merender karakter (default: Camera.main)

    [Header("Pengaturan Scene")]
    [SerializeField] private string sceneTujuan = "Inside-Home";
    [SerializeField] private KeyCode tombolInteraksi = KeyCode.E;
    [Tooltip("Opsional: Spawn Id (PlayerSpawnPoint) tempat Player muncul di scene tujuan.")]
    [SerializeField] private string spawnIdTujuan = "";

    private bool diDekatPintu;

    void Start()
    {
        if (popupE != null)
        {
            if (popupRect == null) popupRect = popupE.GetComponent<RectTransform>();
            popupE.SetActive(false);
        }

        if (targetPlayer == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) targetPlayer = playerObj.transform;
        }

        if (worldCamera == null) worldCamera = Camera.main;

        if (tombolPopup != null) tombolPopup.onClick.AddListener(PindahScene);
    }

    void OnDestroy()
    {
        if (tombolPopup != null) tombolPopup.onClick.RemoveListener(PindahScene);
    }

    void Update()
    {
        if (!diDekatPintu) return;

        PosisikanPopupDiAtasKepala();

        if (!GameplayInputLock.IsLocked && ParhanInput.GetKeyDown(tombolInteraksi)) PindahScene();
    }

    private void PosisikanPopupDiAtasKepala()
    {
        if (popupRect == null || targetPlayer == null || worldCamera == null) return;

        // Canvas memakai Screen Space - Overlay, jadi posisi layar bisa langsung dipakai.
        Vector3 worldPosAboveHead = targetPlayer.position + new Vector3(offsetX, offsetY, 0f);
        popupRect.position = worldCamera.WorldToScreenPoint(worldPosAboveHead);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (targetPlayer == null) targetPlayer = other.transform;
        diDekatPintu = true;

        if (popupE != null)
        {
            popupE.SetActive(true);
            PosisikanPopupDiAtasKepala();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        diDekatPintu = false;
        if (popupE != null) popupE.SetActive(false);
    }

    public void PindahScene()
    {
        if (!diDekatPintu || GameplayInputLock.IsLocked) return;

        if (!Application.CanStreamedLevelBeLoaded(sceneTujuan))
        {
            Debug.LogError($"Scene '{sceneTujuan}' tidak ada di Build Settings.", this);
            return;
        }

        PlayerSpawnPoint.PendingSpawnId = string.IsNullOrEmpty(spawnIdTujuan) ? null : spawnIdTujuan;
        SceneManager.LoadScene(sceneTujuan);
    }
}
