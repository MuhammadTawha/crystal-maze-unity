using UnityEngine;
using UnityEngine.InputSystem;

// Controls the player: walking, jumping, and getting hurt.
public class PlayerController : MonoBehaviour
{
    [Header("Input Actions (from Assets/Input/GameControls)")]
    public InputActionReference moveAction;   // WASD / Arrow keys
    public InputActionReference jumpAction;   // Space

    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpForce = 5f;             // about 1.3 m high: enough for spikes, much lower than the 2.2 m walls
    public float groundCheckDistance = 1.0f; // how far below the player we look for the floor

    [Header("Getting Hurt")]
    public float invincibleTime = 1.5f;      // seconds of safety after being hit
    private float invincibleTimer = 0f;

    [Header("Sounds")]
    public AudioClip jumpSound;
    public AudioClip hurtSound;

    // Components
    private Rigidbody rb;
    private AudioSource audioSource;
    private Renderer[] renderers;  // all visible parts of the player (body + visor)
    private Vector2 moveInput;

    void OnEnable()
    {
        // Input actions must be enabled before they can be read.
        moveAction.action.Enable();
        jumpAction.action.Enable();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
        renderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        // No control while paused or after the game has ended.
        if (Time.timeScale == 0f || GameManager.instance.gameEnded)
        {
            moveInput = Vector2.zero;
            return;
        }

        // Read the keyboard: x = left/right, y = forward/back
        moveInput = moveAction.action.ReadValue<Vector2>();

        // Jump only when standing on the ground (no flying!)
        if (jumpAction.action.WasPressedThisFrame() && IsGrounded())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            audioSource.PlayOneShot(jumpSound);
        }

        Blink();
    }

    // FixedUpdate runs in step with the physics engine. Rigidbody movement goes here.
    void FixedUpdate()
    {
        // Turn the 2D input into a 3D direction on the floor (x and z).
        Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y) * moveSpeed;

        // Keep the current up/down speed so gravity and jumping still work.
        rb.linearVelocity = new Vector3(move.x, rb.linearVelocity.y, move.z);

        // Face the direction we are walking.
        if (move != Vector3.zero)
        {
            rb.MoveRotation(Quaternion.LookRotation(move));
        }
    }

    bool IsGrounded()
    {
        // Shoot an invisible ray straight down. If it hits something close, we are on the ground.
        // QueryTriggerInteraction.Ignore = don't count trigger colliders like crystals.
        return Physics.Raycast(transform.position, Vector3.down, groundCheckDistance, ~0, QueryTriggerInteraction.Ignore);
    }

    void Blink()
    {
        // After being hit, flash on and off until the timer runs out.
        bool visible = true;
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;
            visible = (int)(invincibleTimer * 10) % 2 == 0; // switches every 0.1 seconds
        }
        foreach (Renderer r in renderers)
        {
            r.enabled = visible;
        }
    }

    // Called every physics step while we are touching a solid collider.
    void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            TakeDamage();
        }
    }

    // Called every physics step while we are inside a trigger collider.
    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Spike"))
        {
            TakeDamage();
        }
    }

    void TakeDamage()
    {
        // Ignore damage while blinking, so one hit can't take all our health.
        if (invincibleTimer > 0f || GameManager.instance.gameEnded) return;

        invincibleTimer = invincibleTime;
        audioSource.PlayOneShot(hurtSound);
        GameManager.instance.LoseHealth();
    }
}
