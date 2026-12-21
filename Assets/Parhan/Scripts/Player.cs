using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Vector2 moveInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        // Footstep audio (Assets/Resources/Audio/Jalan.wav, played in slices).
        if (!TryGetComponent(out PlayerFootsteps _)) gameObject.AddComponent<PlayerFootsteps>();
    }

    void Update()
    {
        // Popups / dialogs block movement.
        if (GameplayInputLock.IsLocked)
        {
            moveInput = Vector2.zero;
            return;
        }

        float x = 0f;
        float y = 0f;

        // WASD atau tombol panah, sama seperti pemain versi lokal.
        if (ParhanInput.GetKey(KeyCode.A) || ParhanInput.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (ParhanInput.GetKey(KeyCode.D) || ParhanInput.GetKey(KeyCode.RightArrow)) x += 1f;
        if (ParhanInput.GetKey(KeyCode.S) || ParhanInput.GetKey(KeyCode.DownArrow)) y -= 1f;
        if (ParhanInput.GetKey(KeyCode.W) || ParhanInput.GetKey(KeyCode.UpArrow)) y += 1f;

        moveInput = new Vector2(x, y).normalized;
    }

    void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }
}
