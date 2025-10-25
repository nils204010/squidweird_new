using UnityEngine;

public class PlayerSwinging : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public LineRenderer lineRenderer;

    [Header("Swinging Mechanics")]
    public float swingForce = 4f;
    public float ropeAdjustSpeed = 5f;

    [Header("Attachment")]
    public float attachRange = 5f;
    public string anchorTag = "AnchorPoint";
    public float minRopeLength = 1f; // The shortest the rope can be

    private Rigidbody2D rb;
    private DistanceJoint2D distanceJoint; // Using the correct joint
    private bool isSwinging = false;
    private Transform currentAnchor;

    private PlayerMovement playerMovementScript;


    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        // We will add and destroy the joint in code, but disable it to start.
        gameObject.AddComponent<DistanceJoint2D>().enabled = false;
        distanceJoint = GetComponent<DistanceJoint2D>();
        lineRenderer.enabled = false;


        //Get Movement Script so we can disable it during Swinging
        playerMovementScript = GetComponent<PlayerMovement>(); 

    }

    void Update()
    {
        HandleInput();
        HandleRopeVisuals();

        // The length adjustment must happen in Update, not FixedUpdate,
        // to feel responsive to input.
        if (isSwinging)
        {
            HandleRopeLength();
        }
    }

    private void FixedUpdate()
    {
        // Physics-based movement should be in FixedUpdate.
        if (isSwinging)
        {
            HandleSwingingMovement();
        }
    }

    private void HandleInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (isSwinging)
            {
                DetachRope();
            }
            else
            {
                TryAttachRope();
            }
        }
    }

    private void TryAttachRope()
    {
        Vector2 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        GameObject[] anchors = GameObject.FindGameObjectsWithTag(anchorTag);

        Transform closestAnchor = null;
        float closestDist = attachRange;

        foreach (var anchor in anchors)
        {
            float dist = Vector2.Distance(anchor.transform.position, mouseWorldPos);
            if (dist <= closestDist)
            {
                closestAnchor = anchor.transform;
                closestDist = dist;
            }
        }

        if (closestAnchor != null)
        {
            // Capture velocity to preserve momentum for the swing
            Vector2 previousVelocity = rb.linearVelocity;
            
            isSwinging = true;
            currentAnchor = closestAnchor;
            
            // Configure and enable the DistanceJoint2D
            distanceJoint.enabled = true;
            distanceJoint.connectedAnchor = currentAnchor.position;
            distanceJoint.distance = Vector2.Distance(transform.position, currentAnchor.position);
            
            // Re-apply velocity to start the pendulum motion
            rb.linearVelocity = previousVelocity;

            if (playerMovementScript != null)
        {
            playerMovementScript.enabled = false;
        }

            lineRenderer.enabled = true;
        }
    }

    private void DetachRope()
    {
        isSwinging = false;
        distanceJoint.enabled = false;
        lineRenderer.enabled = false;
        currentAnchor = null;

        if (playerMovementScript != null)
    {
        playerMovementScript.enabled = true;
    }
    }

    private void HandleRopeVisuals()
    {
        if (isSwinging)
        {
            lineRenderer.SetPosition(0, transform.position);
            lineRenderer.SetPosition(1, currentAnchor.position);
        }
    }

    private void HandleSwingingMovement()
    {
        float horizontalInput = Input.GetAxis("Horizontal");
        if (horizontalInput != 0)
        {
            // Apply force perpendicular to the rope to gain momentum
            Vector2 perpendicularDirection = new Vector2(- (currentAnchor.position.y - transform.position.y), (currentAnchor.position.x - transform.position.x)).normalized;
            rb.AddForce(perpendicularDirection * horizontalInput * swingForce);
        }
    }

    private void HandleRopeLength()
    {
        // Shorten the rope with 'W'
        if (Input.GetKey(KeyCode.W))
        {
            distanceJoint.distance -= ropeAdjustSpeed * Time.deltaTime;
        }

        // Lengthen the rope with 'S'
        if (Input.GetKey(KeyCode.S))
        {
            distanceJoint.distance += ropeAdjustSpeed * Time.deltaTime;
        }
        
        // Clamp the distance to ensure it doesn't get too short
        distanceJoint.distance = Mathf.Max(distanceJoint.distance, minRopeLength);
    }
}