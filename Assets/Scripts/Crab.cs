using UnityEngine;

public class CrabEnemy : MonoBehaviour
{
    [Header("Patrol Area")]
    public Transform startPoint;   // leeres GameObject
    public Transform endPoint;     // leeres GameObject

    [Header("Speed Settings")]
    public float minSpeed = 0.5f;
    public float maxSpeed = 2.5f;
    public float speedChangeIntervalMin = 1.5f;
    public float speedChangeIntervalMax = 4f;

    [Header("Direction Change")]
    [Range(0f, 1f)]
    public float randomTurnChance = 0.005f;

    [Header("Enemy Interaction")]
    public GameObject deathCanvas;          // GameOver Canvas
    public GameObject despawnTriggerObject; // optional

    [Header("References")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    private float currentSpeed;
    private int moveDirection = 1; // 1 = rechts, -1 = links
    private float speedTimer;

    void Start()
    {
        if (startPoint == null || endPoint == null)
        {
            Debug.LogError("CrabEnemy: StartPoint oder EndPoint fehlt!");
            enabled = false;
            return;
        }

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        // Rigidbody sicherstellen
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // Collider sicherstellen
        if (GetComponent<Collider2D>() == null)
        {
            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
        }

        PickNewSpeed();
        ResetSpeedTimer();

        moveDirection = Random.value > 0.5f ? 1 : -1;
        UpdateSpriteDirection();
    }

    void Update()
    {
        HandleMovement();
        HandleRandomDirectionChange();
        HandleRandomSpeedChange();
        UpdateAnimation();
    }

    // ---------------- MOVEMENT ----------------

    private void HandleMovement()
    {
        float leftX = Mathf.Min(startPoint.position.x, endPoint.position.x);
        float rightX = Mathf.Max(startPoint.position.x, endPoint.position.x);

        Vector3 pos = transform.position;
        pos.x += moveDirection * currentSpeed * Time.deltaTime;

        if (pos.x <= leftX)
        {
            pos.x = leftX;
            moveDirection = 1;
            UpdateSpriteDirection();
        }
        else if (pos.x >= rightX)
        {
            pos.x = rightX;
            moveDirection = -1;
            UpdateSpriteDirection();
        }

        transform.position = pos;
    }

    private void HandleRandomDirectionChange()
    {
        if (Random.value < randomTurnChance)
        {
            moveDirection *= -1;
            UpdateSpriteDirection();
        }
    }

    private void HandleRandomSpeedChange()
    {
        speedTimer -= Time.deltaTime;
        if (speedTimer <= 0f)
        {
            PickNewSpeed();
            ResetSpeedTimer();
        }
    }

    private void PickNewSpeed()
    {
        currentSpeed = Random.Range(minSpeed, maxSpeed);
    }

    private void ResetSpeedTimer()
    {
        speedTimer = Random.Range(speedChangeIntervalMin, speedChangeIntervalMax);
    }

    private void UpdateSpriteDirection()
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = moveDirection < 0;
    }

    // ---------------- ANIMATION ----------------

    private void UpdateAnimation()
    {
        if (animator == null) return;

        bool isWalking = Mathf.Abs(currentSpeed) > 0.01f;
        animator.SetBool("isWalking", isWalking);
    }

    // ---------------- COLLISIONS ----------------

    void OnTriggerEnter2D(Collider2D col)
    {
        // Beard / Strands
        BeardSegmentProxy proxy = col.GetComponent<BeardSegmentProxy>();
        if (proxy != null)
        {
            proxy.Break();
            return;
        }

        // Player
        if (col.CompareTag("Player"))
        {
            if (deathCanvas != null)
                deathCanvas.SetActive(true);

            Time.timeScale = 0f;
            return;
        }

        // Optionaler Despawn
        if (despawnTriggerObject != null && col.gameObject == despawnTriggerObject)
        {
            Destroy(gameObject);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (startPoint == null || endPoint == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            new Vector3(startPoint.position.x, transform.position.y, 0),
            new Vector3(endPoint.position.x, transform.position.y, 0)
        );
    }
#endif
}
