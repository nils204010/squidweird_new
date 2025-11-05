using UnityEngine;
using System.Collections.Generic;

public class BeardVisualizer2D_GrapplePhysics : MonoBehaviour
{
    [Header("Strand Settings")]
    public int strandCount = 3;
    public int segmentsPerStrand = 8;
    public float segmentLength = 0.2f;
    public GameObject segmentPrefab;

    [Header("Player Settings")]
    public float playerRadius = 0.5f;
    public Vector2 offsetDirection = Vector2.down;
    public float extraOffset = 0.05f;

    [Header("Physics Settings")]
    public float gravityScale = 1f;
    public float springFrequency = 5f;
    public float springDamping = 0.8f;

    [Header("Grapple Settings")]
    public LayerMask anchorLayer;
    public float shootForce = 20f;
    public float attachThreshold = 0.15f;

    private List<BeardStrand> strands = new List<BeardStrand>();
    private BeardStrand activeStrand = null;

    #region Unity Methods

    void Start()
    {
        if (segmentPrefab == null)
        {
            Debug.LogError("Segment prefab is not assigned!");
            return;
        }

        InitializeStrands();

        // Set the first strand as active by default
        if (strands.Count > 0)
            SetActiveStrand(strands[0]);
    }

    void Update()
    {
        HandleMouseInput();
        HandleMouseWheel();
    }

    void FixedUpdate()
    {
        foreach (var strand in strands)
        {
            UpdateStrandBase(strand);      // Keep first segment anchored to player
            UpdateShooting(strand);        // Move the last segment if shooting
        }
    }

    #endregion

    #region Input Handling

    // Handle left mouse hold for shooting and right click for detaching
    void HandleMouseInput()
    {
        if (activeStrand != null)
        {
            activeStrand.isShooting = Input.GetMouseButton(0);

            if (Input.GetMouseButtonDown(1))
            {
                DetachActiveStrand();
            }
        }
    }

    // Switch active strand using mouse wheel
    void HandleMouseWheel()
    {
        if (strands.Count == 0) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll == 0f) return;

        int currentIndex = activeStrand != null ? strands.IndexOf(activeStrand) : -1;

        if (scroll > 0f) currentIndex++;
        else if (scroll < 0f) currentIndex--;

        // Wrap around index
        if (currentIndex >= strands.Count) currentIndex = 0;
        if (currentIndex < 0) currentIndex = strands.Count - 1;

        SetActiveStrand(strands[currentIndex]);
    }

    #endregion

    #region Strand Management

    // Create initial strands around the player
    void InitializeStrands()
    {
        float angleStep = 360f / strandCount;
        for (int i = 0; i < strandCount; i++)
        {
            float angle = i * angleStep;
            Vector2 dir = Quaternion.Euler(0, 0, angle) * Vector2.up;
            CreateStrand(dir);
        }
    }

    void CreateStrand(Vector2 direction)
    {
        BeardStrand strand = new BeardStrand();
        Vector2 firstSegmentOffset = offsetDirection.normalized * (playerRadius + extraOffset);
        Vector2 currentPos = (Vector2)transform.position + firstSegmentOffset;

        BeardSegment previous = null;

        for (int i = 0; i < segmentsPerStrand; i++)
        {
            BeardSegment seg = new BeardSegment();
            seg.gameObject = Instantiate(segmentPrefab, currentPos, Quaternion.identity, transform);

            Rigidbody2D rb = seg.gameObject.GetComponent<Rigidbody2D>();
            if (rb == null) rb = seg.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = gravityScale;
            rb.mass = 0.1f;
            seg.rigidbody = rb;

            // Connect segments with spring joints
            if (previous != null)
            {
                SpringJoint2D sj = seg.gameObject.AddComponent<SpringJoint2D>();
                sj.connectedBody = previous.rigidbody;
                sj.autoConfigureDistance = false;
                sj.distance = segmentLength;
                sj.dampingRatio = springDamping;
                sj.frequency = springFrequency;
            }

            // First segment is kinematic and anchored to player
            if (i == 0)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                seg.gameObject.transform.position = (Vector2)transform.position + firstSegmentOffset;
            }

            seg.previous = previous;
            strand.segments.Add(seg);
            previous = seg;

            currentPos += direction * segmentLength;
        }

        strands.Add(strand);
    }

    // Set which strand is currently active and highlight it
    void SetActiveStrand(BeardStrand strand)
    {
        if (activeStrand != null) HighlightStrand(activeStrand, false);

        activeStrand = strand;
        HighlightStrand(activeStrand, true);
    }

    // Highlight or unhighlight a strand for visual feedback
    void HighlightStrand(BeardStrand strand, bool highlight)
    {
        Color col = highlight ? Color.red : Color.white;
        foreach (var seg in strand.segments)
        {
            SpriteRenderer sr = seg.gameObject.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = col;
        }
    }

    #endregion

    #region Strand Physics

    // Keep the first segment attached to the player
    void UpdateStrandBase(BeardStrand strand)
    {
        if (strand.segments.Count == 0) return;
        BeardSegment first = strand.segments[0];
        if (first == null) return;

        Vector2 offset = offsetDirection.normalized * (playerRadius + extraOffset);
        first.gameObject.transform.position = (Vector2)transform.position + offset;
    }

    // Move the last segment towards the mouse when shooting
    void UpdateShooting(BeardStrand strand)
    {
        if (!strand.isShooting || strand.segments.Count == 0) return;

        BeardSegment last = GetLastSegment(strand);
        if (last == null || last.rigidbody == null) return;

        ShootLastSegment(last);

        // Check if the last segment hits an anchor
        RaycastHit2D hit = Physics2D.Raycast(last.gameObject.transform.position, Vector2.zero, 0f, anchorLayer);
        if (hit.collider != null)
        {
            AttachStrand(strand, last, hit.collider.transform);
        }
    }

    // Get the last segment of a strand
    BeardSegment GetLastSegment(BeardStrand strand)
    {
        if (strand.segments.Count == 0) return null;
        return strand.segments[strand.segments.Count - 1];
    }

    // Apply force to move the last segment toward the mouse
    void ShootLastSegment(BeardSegment last)
    {
        Vector2 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mouseWorld - (Vector2)last.gameObject.transform.position;
        last.rigidbody.AddForce(dir.normalized * shootForce, ForceMode2D.Force);
    }

    // Attach the strand to the anchor point
    void AttachStrand(BeardStrand strand, BeardSegment last, Transform anchor)
    {
        if (strand.isAttached) return;

        Rigidbody2D anchorBody = anchor.GetComponent<Rigidbody2D>();
        if (anchorBody == null)
        {
            anchorBody = anchor.gameObject.AddComponent<Rigidbody2D>();
            anchorBody.bodyType = RigidbodyType2D.Static;
        }

        SpringJoint2D sj = last.gameObject.AddComponent<SpringJoint2D>();
        sj.connectedBody = anchorBody;
        sj.autoConfigureDistance = false;
        sj.distance = 0f;
        sj.dampingRatio = springDamping;
        sj.frequency = springFrequency;

        strand.isAttached = true;
        strand.isShooting = false;
        strand.targetAnchor = anchor;
    }

    // Detach the active strand from its anchor (segments remain intact)
    void DetachActiveStrand()
    {
        if (activeStrand == null || activeStrand.targetAnchor == null) return;

        BeardSegment last = GetLastSegment(activeStrand);
        if (last != null)
        {
            SpringJoint2D[] joints = last.gameObject.GetComponents<SpringJoint2D>();
            foreach (var sj in joints)
            {
                // Only destroy the joint connected to the anchor
                if (sj.connectedBody != null && sj.connectedBody.transform == activeStrand.targetAnchor)
                {
                    Destroy(sj);
                }
            }
        }

        activeStrand.isAttached = false;
        activeStrand.targetAnchor = null;
    }

    #endregion
}

[System.Serializable]
public class BeardStrand
{
    public List<BeardSegment> segments = new List<BeardSegment>();
    public bool isAttached = false;
    public bool isShooting = false;
    public Transform targetAnchor;
}

[System.Serializable]
public class BeardSegment
{
    public GameObject gameObject;
    public Rigidbody2D rigidbody;
    public BeardSegment previous;
}
