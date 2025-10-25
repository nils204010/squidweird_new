using UnityEngine;

[RequireComponent(typeof(LineRenderer), typeof(Rigidbody2D))]
public class Pendulum : MonoBehaviour
{
    [Header("Rope Settings")]
    public float attachRange = 2f;
    public float maxRopeLength = 10f;
    public float ropeShortenSpeed = 5f;
    public float swingForce = 15f;
    public LayerMask attachableLayer;

    private LineRenderer line;
    private Rigidbody2D rb;
    private Transform currentAnchor;
    private bool isAttached = false;
    private float ropeLength;

    public bool IsAttached => isAttached;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        line = GetComponent<LineRenderer>();
        line.enabled = false;

        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
    }

    void FixedUpdate()
    {
        if (isAttached && currentAnchor != null)
        {
            Vector2 playerPos = rb.position;
            Vector2 anchorPos = currentAnchor.position;

            // --- Shorten/lengthen rope ---
            if (Input.GetKey(KeyCode.W))
                ropeLength = Mathf.Max(0.5f, ropeLength - ropeShortenSpeed * Time.fixedDeltaTime);
            if (Input.GetKey(KeyCode.S))
                ropeLength = Mathf.Min(maxRopeLength, ropeLength + ropeShortenSpeed * Time.fixedDeltaTime);

            // --- Calculate rope vector ---
            Vector2 dir = playerPos - anchorPos;
            float currentLength = dir.magnitude;
            Vector2 dirNorm = dir.normalized;

            // --- Constraint force along rope ---
            float diff = currentLength - ropeLength;
            Vector2 constraintForce = -dirNorm * diff / Time.fixedDeltaTime; // instant correction
            rb.AddForce(constraintForce, ForceMode2D.Force);

            // --- Tangential swing assist ---
            Vector2 tangent = new Vector2(-dirNorm.y, dirNorm.x);
            float horizontalInput = Input.GetAxis("Horizontal"); // A/D or Left/Right arrows
            rb.AddForce(tangent * horizontalInput * swingForce, ForceMode2D.Force);
        }
    }

    void Update()
    {
        HandleInput();
        UpdateRopeVisual();
    }

    void HandleInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            TryAttachRope();
        }
        if (Input.GetMouseButtonUp(0))
        {
            DetachRope();
        }
    }

    void TryAttachRope()
    {
        Vector2 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        GameObject[] anchors = GameObject.FindGameObjectsWithTag("AnchorPoint");

        currentAnchor = null;
        float closestDist = attachRange;

        foreach (var a in anchors)
        {
            float d = Vector2.Distance(a.transform.position, mouseWorldPos);
            if (d <= closestDist)
            {
                currentAnchor = a.transform;
                closestDist = d;
            }
        }

        if (currentAnchor != null)
        {
            ropeLength = Vector2.Distance(rb.position, currentAnchor.position);
            isAttached = true;
            line.enabled = true;
        }
    }

    void DetachRope()
    {
        isAttached = false;
        currentAnchor = null;
        line.enabled = false;
    }

    void UpdateRopeVisual()
    {
        if (isAttached && currentAnchor != null)
        {
            line.SetPosition(0, transform.position);
            line.SetPosition(1, currentAnchor.position);
        }
    }
}