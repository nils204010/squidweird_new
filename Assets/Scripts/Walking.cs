using UnityEngine;

public class Walking : MonoBehaviour
{
    [Header("Movement")]
    public float moveForce = 60f;
    public float maxMoveSpeed = 6f;
    public float brakeForce = 80f;
    public float jumpForce = 7f;
    public float childForceMultiplier = 0.7f;

    [Header("Components")]
    public Rigidbody2D rb;
    public Transform groundCheck;
    public LayerMask groundLayer;

    [Header("Visuals")]
    public Animator bodyAnimator;   // Animator auf Head
    public Animator eyesAnimator;   // Animator auf Eyes
    public SpriteRenderer spriteRenderer; // SpriteRenderer für Flip

    private bool isGrounded = false;
    private float moveInput;
    private int groundContacts = 0;

    // Jump / Animation State
    private bool isJumping = false;
    private int jumpDirection = 1; // -1 = links, +1 = rechts

    void Awake()
    {
        // Body Animator auf Head automatisch finden
        if (bodyAnimator == null)
        {
            Transform head = transform.Find("Head");
            if (head != null)
                bodyAnimator = head.GetComponent<Animator>();
        }

        // Eyes Animator auf Eyes automatisch finden
        if (eyesAnimator == null)
        {
            Transform eyes = transform.Find("Eyes");
            if (eyes != null)
                eyesAnimator = eyes.GetComponent<Animator>();
        }

        // SpriteRenderer für Flip
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Fehlerprüfung
        if (bodyAnimator == null)
            Debug.LogError("Walking: Kein Body Animator gefunden!");
        if (eyesAnimator == null)
            Debug.LogWarning("Walking: Kein Eyes Animator gefunden! Augen werden nicht gesteuert.");
        if (spriteRenderer == null)
            Debug.LogError("Walking: Kein SpriteRenderer gefunden!");
    }

    void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        // --- Sprite spiegeln ---
        if (moveInput < 0)
        {
            Vector3 scale = spriteRenderer.transform.localScale;
            scale.x = -Mathf.Abs(scale.x);
            spriteRenderer.transform.localScale = scale;
        }
        else if (moveInput > 0)
        {
            Vector3 scale = spriteRenderer.transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            spriteRenderer.transform.localScale = scale;
        }

        // --- Walking Bool ---
        bool isWalking = isGrounded && Mathf.Abs(moveInput) > 0.01f;
        if (bodyAnimator != null)
            bodyAnimator.SetBool("isWalking", isWalking);

        // --- Augen nur anzeigen, wenn auf dem Boden ---
        if (eyesAnimator != null)
        {
            eyesAnimator.gameObject.SetActive(isGrounded);

            if (isGrounded)
                UpdateEyesLookDirection(); // nur Blickrichtung setzen, wenn sichtbar
        }

        // --- Springen ---
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            jumpDirection = moveInput < 0 ? -1 : 1;
            isJumping = true;

            if (bodyAnimator != null)
            {
                bodyAnimator.SetBool("isJumpingRight", jumpDirection == 1);
                bodyAnimator.SetBool("isJumpingLeft", jumpDirection == -1);
            }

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
            if (moveInput != 0)
            {
                if (Mathf.Abs(vx) < maxMoveSpeed)
                    rb.AddForce(new Vector2(moveInput * moveForce, 0), ForceMode2D.Force);
            }
            else
            {
                if (Mathf.Abs(vx) > 0.1f)
                    rb.AddForce(new Vector2(-Mathf.Sign(vx) * brakeForce, 0), ForceMode2D.Force);
            }
        }
    }

    private void UpdateEyesLookDirection()
    {
        if (eyesAnimator == null) return;

        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 delta = mouseWorldPos - transform.position;

        bool left = delta.x < 0f;
        bool up = delta.y > 0f;

        eyesAnimator.SetBool("isLookingLeftUp", left && up);
        eyesAnimator.SetBool("isLookingLeftDown", left && !up);
        eyesAnimator.SetBool("isLookingRightUp", !left && up);
        eyesAnimator.SetBool("isLookingRightDown", !left && !up);
    }

    // --- GroundCheck ---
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
        bool wasGrounded = isGrounded;
        isGrounded = groundContacts > 0;

        // Landung → Animation stoppen
        if (!wasGrounded && isGrounded && isJumping)
        {
            isJumping = false;
            if (bodyAnimator != null)
            {
                bodyAnimator.SetBool("isJumpingRight", false);
                bodyAnimator.SetBool("isJumpingLeft", false);
            }
        }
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
