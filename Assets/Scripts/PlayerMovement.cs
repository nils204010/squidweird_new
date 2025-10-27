using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float MoveSpeed = 8f;         // How fast the player moves on the ground.
    public float JumpForce = 15f;        // The upward force applied when jumping.
    public float AirControlForce = 10f;  // The force applied to change direction in the air.
    public float MaxAirSpeed = 7f;       // The maximum horizontal speed the player can reach via air control.

    [Header("Ground Check")]
    public LayerMask GroundLayer;        // A mask to determine what is considered ground.
    private BoxCollider2D playerCollider; // A reference to the player's own collider for the ground check.

    [Header("Coyote Time")]
    public float CoyoteTime = 0.2f; // time in seconds, in which player is still able to jump after leaving a platform
    private float coyoteTimeCounter;

    [Header("Jump Buffer")]
    public float JumpBufferTime = 0.1f;  // time in seconds to buffer a jump input
    private float jumpBufferCounter;

    private Rigidbody2D _rigidbody;
    private float moveX;

    void Start()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<BoxCollider2D>();
    }

    void Update()
    {
        // Get horizontal input in Update for responsiveness.
        moveX = Input.GetAxisRaw("Horizontal");

        // Update Coyote Time
        if (IsGrounded())
        {
            coyoteTimeCounter = CoyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        // Jump Buffer: store jump input for a short duration
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferCounter = JumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // Handle jump input with coyote time and jump buffer
        if (jumpBufferCounter > 0f && coyoteTimeCounter > 0f)
        {
            // Set the vertical velocity directly for a consistent jump height, leaving horizontal momentum untouched.
            _rigidbody.velocity = new Vector2(_rigidbody.velocity.x, JumpForce);

            // consume both coyote time and jump buffer
            coyoteTimeCounter = 0f;
            jumpBufferCounter = 0f;
        }
    }

    private bool IsGrounded()
    {
        // Use a BoxCast to check for ground just below the player. This is a reliable method.
        float extraHeight = 0.1f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(playerCollider.bounds.center, playerCollider.bounds.size, 0f, Vector2.down, extraHeight, GroundLayer);
        return raycastHit.collider != null;
    }

    void FixedUpdate()
    {
        // All physics should be handled in FixedUpdate.
        if (IsGrounded())
        {
            // --- GROUND MOVEMENT ---
            // On the ground, we set the velocity directly. This provides snappy, responsive controls
            // and immediately stops the player when keys are released.
            _rigidbody.velocity = new Vector2(moveX * MoveSpeed, _rigidbody.velocity.y);
        }
        else // --- AIR MOVEMENT ---
        {
            // This is the critical fix.
            // We ONLY apply force if the player is actively trying to move.
            // If moveX is 0, we do nothing, allowing momentum from swings and jumps to persist.
            if (moveX != 0)
            {
                // Check if we are moving away from the intended direction OR if we are below our max air speed.
                // This allows the player to "brake" and change direction, but prevents them from accelerating infinitely.
                if (Mathf.Sign(moveX) != Mathf.Sign(_rigidbody.velocity.x) || Mathf.Abs(_rigidbody.velocity.x) < MaxAirSpeed)
                {
                    // Add a force to the player. This influences their movement instead of overriding it.
                    // ForceMode2D.Force is the default and works well here, as it considers the Rigidbody's mass.
                    _rigidbody.AddForce(new Vector2(moveX * AirControlForce, 0f));
                }
            }
        }
    }
}
