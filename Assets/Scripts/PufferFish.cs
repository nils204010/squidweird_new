using UnityEngine;

public class PufferfishEnemy : MonoBehaviour
{
    [Header("Movement Settings")]
    public Transform pointA;
    public Transform pointB;
    public float moveSpeed = 2f;
    public bool startFacingRight = true;

    [Header("Jump Settings")]
    public float jumpHeight = 1f;
    public float jumpDistance = 1f;
    [Range(0f, 1f)]
    public float jumpChance = 0.01f;

    [Header("References")]
    public GameObject deathCanvas;           // GameOver Canvas
    public GameObject despawnTriggerObject;  // Objekt bei dem Pufferfish despawnt

    private Vector2 targetPoint;
    private bool movingRight;
    private float originalY;
    private Rigidbody2D rb;
    private bool isJumping = false;
    private SpriteRenderer sr;  // SpriteRenderer zum Spiegeln

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        movingRight = startFacingRight;
        targetPoint = movingRight ? pointB.position : pointA.position;
        originalY = transform.position.y;

        sr = GetComponent<SpriteRenderer>();
        if (sr == null)
            sr = gameObject.AddComponent<SpriteRenderer>();

        // Collider sicherstellen
        if (GetComponent<CircleCollider2D>() == null)
        {
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
        }

        UpdateSpriteDirection(); // initiale Ausrichtung
    }

    void Update()
    {
        if (pointA == null || pointB == null) return;

        HandleMovement();
        HandleRandomJump();
    }

    private void HandleMovement()
    {
        Vector3 pos = transform.position;
        float step = moveSpeed * Time.deltaTime;
        pos.x = Mathf.MoveTowards(pos.x, targetPoint.x, step);

        if (Mathf.Approximately(pos.x, targetPoint.x))
        {
            movingRight = !movingRight;
            targetPoint = movingRight ? pointB.position : pointA.position;
        }

        transform.position = pos;

        UpdateSpriteDirection(); // Sprite in Bewegungsrichtung spiegeln
    }

    private void UpdateSpriteDirection()
    {
        if (sr != null)
            sr.flipX = !movingRight; // movingRight = true → Sprite normal, false → gespiegelt
    }

    private void HandleRandomJump()
    {
        if (isJumping) return;

        // Abstand zur Grenze prüfen
        float distanceToBoundary = movingRight
            ? pointB.position.x - transform.position.x
            : transform.position.x - pointA.position.x;

        if (jumpDistance >= distanceToBoundary)
            return;

        if (Random.value < jumpChance)
        {
            StartCoroutine(JumpCoroutine());
        }
    }

    private System.Collections.IEnumerator JumpCoroutine()
    {
        isJumping = true;

        float jumpDuration = jumpDistance / moveSpeed;
        float elapsed = 0f;
        Vector3 startPos = transform.position;

        while (elapsed < jumpDuration)
        {
            float t = elapsed / jumpDuration;

            float newY = startPos.y + Mathf.Sin(t * Mathf.PI) * jumpHeight;
            float newX = Mathf.MoveTowards(startPos.x, targetPoint.x, moveSpeed * elapsed);

            transform.position = new Vector3(newX, newY, transform.position.z);

            elapsed += Time.deltaTime;
            yield return null;
        }

        Vector3 finalPos = transform.position;
        finalPos.y = originalY;
        transform.position = finalPos;

        isJumping = false;
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        // Tentakel / Beard
        BeardSegmentProxy proxy = col.GetComponent<BeardSegmentProxy>();
        if (proxy != null)
        {
            proxy.Break();
            //Destroy(gameObject);
            return;
        }

        // Player
        if (col.CompareTag("Player"))
        {
            if (deathCanvas != null)
                deathCanvas.SetActive(true);

            Time.timeScale = 0f;
        }

        // Despawn Trigger Object
        if (despawnTriggerObject != null && col.gameObject == despawnTriggerObject)
        {
            Destroy(gameObject);
            return;
        }
    }
}
