using UnityEngine;
using UnityEngine.InputSystem;

// Controls the player: walking, jumping, getting hurt and the Pulse Core power-up.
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

    [Header("Pulse Core power-up")]
    public GameObject aura;                  // glow ring, sparks and light around the player
    public float poweredSpeedBonus = 1.2f;   // 20% faster while powered up
    public AudioClip powerUpSound;
    public AudioClip powerDownSound;
    public AudioClip tickSound;
    private float pulseTimer = 0f;
    private float pulseDuration = 1f;
    private int lastTickSecond = 0;

    [Header("Exit arrow")]
    public Transform exitArrow;              // points at the exit once it is open
    [HideInInspector] public Transform exitTarget;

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
        // Hide the aura and arrow first, so "renderers" only holds the body and visor.
        aura.SetActive(false);
        exitArrow.gameObject.SetActive(false);
        renderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        UpdatePulse();
        UpdateExitArrow();

        // No control while paused, during the level intro or after the level has ended.
        if (Time.timeScale == 0f || !GameManager.instance.IsPlaying())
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
        float speed = IsPowered() ? moveSpeed * poweredSpeedBonus : moveSpeed;

        // Turn the 2D input into a 3D direction on the floor (x and z).
        Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y) * speed;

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

    // ------------------------------------------------------------ Pulse Core
    public void ActivatePulse(float duration)
    {
        pulseTimer = duration;
        pulseDuration = duration;
        aura.SetActive(true);
        audioSource.PlayOneShot(powerUpSound);
        GameManager.instance.PulseStarted();
    }

    public bool IsPowered()
    {
        return pulseTimer > 0f;
    }

    void UpdatePulse()
    {
        if (pulseTimer <= 0f) return;
        if (GameManager.instance.IsPlaying()) pulseTimer -= Time.deltaTime;

        // Show the countdown on the HUD.
        GameManager.instance.hud.ShowPulseTimer(pulseTimer, pulseDuration);

        // In the last 2 seconds the aura flickers and ticks, as a warning.
        if (pulseTimer < 2f)
        {
            aura.SetActive((int)(pulseTimer * 8) % 2 == 0);
            int second = Mathf.CeilToInt(pulseTimer * 2);
            if (second != lastTickSecond)
            {
                lastTickSecond = second;
                audioSource.PlayOneShot(tickSound, 0.6f);
            }
        }

        if (pulseTimer <= 0f)
        {
            aura.SetActive(false);
            audioSource.PlayOneShot(powerDownSound);
            GameManager.instance.hud.HidePulseTimer();
        }
    }

    // ------------------------------------------------------------ Exit arrow
    void UpdateExitArrow()
    {
        if (exitTarget == null) return;

        exitArrow.gameObject.SetActive(true);
        Vector3 toExit = exitTarget.position - transform.position;
        toExit.y = 0f;
        // The arrow is not a child that turns with the player: it stays flat and points at the exit.
        exitArrow.position = transform.position + toExit.normalized * 1.4f + Vector3.down * 0.85f;
        exitArrow.rotation = Quaternion.LookRotation(toExit);
    }

    // ------------------------------------------------------------ Collisions
    // Called once when we first touch a solid collider.
    void OnCollisionEnter(Collision collision)
    {
        if (!IsPowered()) return;

        // Powered up: touching a robot destroys it, touching the Warden hurts it.
        GuardRobot robot = collision.gameObject.GetComponent<GuardRobot>();
        if (robot != null) robot.Destroyed();

        WardenBoss warden = collision.gameObject.GetComponent<WardenBoss>();
        if (warden != null) warden.TakeHit();
    }

    // Called every physics step while we are touching a solid collider.
    void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Enemy") && !IsPowered())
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
        if (invincibleTimer > 0f || !GameManager.instance.IsPlaying()) return;

        invincibleTimer = invincibleTime;
        audioSource.PlayOneShot(hurtSound);
        GameManager.instance.LoseHealth();
    }
}
