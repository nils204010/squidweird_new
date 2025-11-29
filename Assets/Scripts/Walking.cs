using UnityEngine;

public class Walking : MonoBehaviour
{
    public float moveForce = 60f;          // Beschleunigung
    public float maxMoveSpeed = 6f;        // Max. Geschwindigkeit
    public float brakeForce = 80f;         // Wie stark der Spieler abbremst
    public float jumpForce = 7f;

    public Rigidbody2D rb;
    private bool isGrounded;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        float move = Input.GetAxisRaw("Horizontal");
        float vx = rb.linearVelocity.x;

        // --- Bewegung am Boden ---
        if (isGrounded)
        {
            // Beschleunigen
            if (move != 0)
            {
                if (Mathf.Abs(vx) < maxMoveSpeed)
                    rb.AddForce(new Vector2(move * moveForce, 0), ForceMode2D.Force);
            }
            else
            {
                // Schnelles Abbremsen
                if (Mathf.Abs(vx) > 0.1f)
                    rb.AddForce(new Vector2(-Mathf.Sign(vx) * brakeForce, 0), ForceMode2D.Force);
            }
        }

        // --- Springen ---
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.AddForce(new Vector2(0, jumpForce), ForceMode2D.Impulse);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        isGrounded = true;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        isGrounded = false;
    }
}