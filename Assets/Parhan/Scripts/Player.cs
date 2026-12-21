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

        if (ParhanInput.GetKey(KeyCode.A)) x -= 1f;
        if (ParhanInput.GetKey(KeyCode.D)) x += 1f;
        if (ParhanInput.GetKey(KeyCode.S)) y -= 1f;
        if (ParhanInput.GetKey(KeyCode.W)) y += 1f;

        moveInput = new Vector2(x, y).normalized;
    }

    void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }
}
