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
    public Animator bodyAnimator;      // Animator auf Head
    public Animator eyesAnimator;      // Animator auf Eyes
    public SpriteRenderer spriteRenderer; // NUR das Körper-Sprite!

    private bool isGrounded = false;
    private float moveInput;
    private int groundContacts = 0;

    private bool isJumping = false;
    private int jumpDirection = 1; // -1 = links, +1 = rechts

    void Awake()
    {
        if (bodyAnimator == null)
            bodyAnimator = transform.Find("Head")?.GetComponent<Animator>();

        if (eyesAnimator == null)
            eyesAnimator = transform.Find("Eyes")?.GetComponent<Animator>();

        // ⚠️ WICHTIG: explizit NUR das Body-Sprite
        if (spriteRenderer == null)
            spriteRenderer = transform.Find("Head/BodySprite")?.GetComponent<SpriteRenderer>();

        if (bodyAnimator == null)
            Debug.LogError("Walking: Kein Body Animator gefunden!");
        if (spriteRenderer == null)
            Debug.LogError("Walking: Kein Body SpriteRenderer gefunden!");
    }

    void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        // -------- NUR SPRITE SPIEGELN --------
        if (moveInput < 0)
            spriteRenderer.flipX = true;
        else if (moveInput > 0)
            spriteRenderer.flipX = false;

        // -------- WALKING BOOL --------
        bool isWalking = isGrounded && Mathf.Abs(moveInput) > 0.01f;
        bodyAnimator?.SetBool("isWalking", isWalking);

        // -------- EYES --------
        if (eyesAnimator != null)
        {
            eyesAnimator.gameObject.SetActive(isGrounded);
            if (isGrounded)
                UpdateEyesLookDirection();
        }

        // -------- JUMP --------
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            jumpDirection = moveInput < 0 ? -1 : 1;
            isJumping = true;

            bodyAnimator?.SetBool("isJumpingRight", jumpDirection == 1);
            bodyAnimator?.SetBool("isJumpingLeft", jumpDirection == -1);

            Vector2 v = rb.linearVelocity;
            v.y = jumpForce;
            rb.linearVelocity = v;

            foreach (Rigidbody2D child in GetComponentsInChildren<Rigidbody2D>())
            {
                if (child != rb)
                {
                    Vector2 cv = child.linearVelocity;
                    cv.y = jumpForce * childForceMultiplier;
                    child.linearVelocity = cv;
                }
            }
        }
    }

    void FixedUpdate()
    {
        float vx = rb.linearVelocity.x;

        if (isGrounded)
        {
            if (moveInput != 0 && Mathf.Abs(vx) < maxMoveSpeed)
                rb.AddForce(Vector2.right * moveInput * moveForce);
            else if (Mathf.Abs(vx) > 0.1f)
                rb.AddForce(Vector2.left * Mathf.Sign(vx) * brakeForce);
        }
    }

    private void UpdateEyesLookDirection()
    {
        Vector3 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 delta = mouse - transform.position;

        bool left = delta.x < 0f;
        bool up = delta.y > 0f;

        eyesAnimator.SetBool("isLookingLeftUp", left && up);
        eyesAnimator.SetBool("isLookingLeftDown", left && !up);
        eyesAnimator.SetBool("isLookingRightUp", !left && up);
        eyesAnimator.SetBool("isLookingRightDown", !left && !up);
    }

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

        if (!wasGrounded && isGrounded && isJumping)
        {
            isJumping = false;
            bodyAnimator?.SetBool("isJumpingRight", false);
            bodyAnimator?.SetBool("isJumpingLeft", false);
        }
    }
}
