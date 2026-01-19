using UnityEngine;

public class Walking : MonoBehaviour
{
    public float moveForce = 60f;
    public float maxMoveSpeed = 6f;
    public float brakeForce = 80f;
    public float jumpForce = 7f;
    public float childForceMultiplier = 0.7f;

    public Rigidbody2D rb;
    public Transform groundCheck;
    public LayerMask groundLayer;

    private bool isGrounded = false;
    private float moveInput;

    private int groundContacts = 0; // zählt Bodenkontakte

    void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            // Spieler springen lassen
            Vector2 parentVelocity = rb.linearVelocity;
            parentVelocity.y = jumpForce;
            rb.linearVelocity = parentVelocity;

            // Kinder springen lassen
            Rigidbody2D[] childRigidbodies = GetComponentsInChildren<Rigidbody2D>();
            foreach (Rigidbody2D childRb in childRigidbodies)
            {
                if (childRb != rb)
                {
                    Vector2 v = childRb.linearVelocity;
                    v.y = jumpForce * childForceMultiplier;
                    childRb.linearVelocity = v;
                }
            }
        }
    }

    void FixedUpdate()
    {
        float vx = rb.linearVelocity.x;

        if (isGrounded)
        {
            // Bewegung
            if (moveInput != 0)
            {
                if (Mathf.Abs(vx) < maxMoveSpeed)
                    rb.AddForce(new Vector2(moveInput * moveForce, 0), ForceMode2D.Force);
            }
            else
            {
                // Bremsen
                if (Mathf.Abs(vx) > 0.1f)
                    rb.AddForce(new Vector2(-Mathf.Sign(vx) * brakeForce, 0), ForceMode2D.Force);
            }
        }
    }

    // --- Trigger für GroundCheck ---
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (((1 << other.gameObject.layer) & groundLayer) != 0)
            groundContacts++;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (((1 << other.gameObject.layer) & groundLayer) != 0)
            groundContacts--;
    }

    private void LateUpdate()
    {
        isGrounded = groundContacts > 0;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            var col = groundCheck.GetComponent<Collider2D>();
            if (col != null)
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
        }
    }
}
