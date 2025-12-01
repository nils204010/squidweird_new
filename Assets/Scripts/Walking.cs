using UnityEngine;

public class Walking : MonoBehaviour
{
    public float moveForce = 60f;
    public float maxMoveSpeed = 6f;
    public float brakeForce = 80f;
    public float jumpForce = 7f;

    public Rigidbody2D rb;
    public Transform groundCheck;       // Empty GameObject am Fuß
    public Vector2 groundCheckSize = new Vector2(0.8f, 0.1f);
    public LayerMask groundLayer;       // Nur Layer "Boden" wird geprüft

    private bool isGrounded = false;
    private float moveInput;

    void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.AddForce(new Vector2(0, jumpForce), ForceMode2D.Impulse);
        }
    }

    void FixedUpdate()
    {
        // --- GroundCheck ---
        isGrounded = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);

        float vx = rb.linearVelocity.x;

        if (isGrounded)
        {
            // Beschleunigen
            if (moveInput != 0)
            {
                if (Mathf.Abs(vx) < maxMoveSpeed)
                    rb.AddForce(new Vector2(moveInput * moveForce, 0), ForceMode2D.Force);
            }
            else
            {
                // Schnell abbremsen
                if (Mathf.Abs(vx) > 0.1f)
                    rb.AddForce(new Vector2(-Mathf.Sign(vx) * brakeForce, 0), ForceMode2D.Force);
            }
        }
    }

    // Optional: Visualisierung im Editor
    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}