using System.Linq;
using UnityEngine;

public class PlayerRopeController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    [HideInInspector] public Rope[] ropes;

    [Header("Swinging")]
    public float swingForce = 5f;
    public float ropeAdjustSpeed = 4f;
    public float attachRange = 8f;
    public string anchorTag = "AnchorPoint";

    private Rigidbody2D rb;

    [Header("Beard Strands")]
    [SerializeField] private int strandCount;
    public float restLength = 3f;            // Ruhe-Länge (bei Attach wird sie gesetzt)
    public float stiffness = 40f;            // Federkonstante (k)
    public float maxTension = 150f;          // wenn überschritten -> Detach/Break
    public float dampingFactor = 0.05f;      // sehr kleiner Dämpfungsfaktor
    public float maxAllowedLength = 25f;
    public float maxAppliedForce = 800f;
    public Color lowTensionColor = Color.green;
    public Color midTensionColor = Color.yellow;
    public Color highTensionColor = Color.red;
    public Vector3 startOffset = Vector3.zero;  // wird vom Controller gesetzt


    [Header("Beard")]
    [SerializeField] private Transform headTransform;
    [SerializeField] private float offsetBelowHead = 0.15f;
    [SerializeField] private float curveAngle = 60f;
    [SerializeField] private float curveDepthFactor = 0.35f;
    public float widthScale = 1.2f;

    private Transform highlightedAnchor;
    private Vector3 originalScale;
    private SpriteRenderer anchorRenderer;
    private Color originalColor;
    [SerializeField] private Color highlightColor = new Color(1f, 0.9f, 0.4f, 1f); // warm glow
    [SerializeField] private float highlightScale = 1.25f;

    private void SetUpBeard()
    {
        Rope ropePrefab = Resources.Load<Rope>("Rope");
        ropes = new Rope[strandCount];

        for (int i = 0; i < strandCount; i++)
        {
            ropes[i] = Instantiate(ropePrefab, new Vector3(0, 0, 0), Quaternion.identity);
            ropes[i].player = transform;
            ropes[i].playerRb = rb;
            ropes[i].restLength = restLength;
            ropes[i].stiffness = stiffness;
            ropes[i].maxTension = maxTension;
            ropes[i].dampingFactor = dampingFactor;
            ropes[i].maxAllowedLength = maxAllowedLength;
            ropes[i].maxAppliedForce = maxAppliedForce;
            ropes[i].lowTensionColor = lowTensionColor;
            ropes[i].midTensionColor = midTensionColor;
            ropes[i].highTensionColor = highTensionColor;
            ropes[i].startOffset = startOffset;
        }
    }

    void Start()
    {
        // The Editor will be much cleaner this way I guess
        SetUpBeard();

        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        if (ropes == null || ropes.Length == 0)
            ropes = GetComponentsInChildren<Rope>(includeInactive: true);

        if (mainCamera == null)
            mainCamera = Camera.main;

        DistributeRopeOffsets();
    }

    void Update()
    {
        HandleInput();
        UpdateAnchorHighlight();

    }

    void FixedUpdate()
    {
        ApplySwingForce();
    }

    // ---------------------------------------------------------------------
    // Input handling (new anchor-based control)
    // ---------------------------------------------------------------------
    void HandleInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            TryAttachClosestRope();
        }
        else if (Input.GetMouseButtonDown(1))
        {
            TryDetachClosestRope();
        }

        HandleRopeLengthAdjustment();
    }

    // Attach the closest unattached rope to the nearest anchor
    void TryAttachClosestRope()
    {
        Transform closestAnchor = GetClosestAnchorToMouse();
        if (closestAnchor == null) return;

        Rope closestUnattached = ropes
            .Where(r => !r.IsAttached())
            .OrderBy(r => Vector2.Distance(r.transform.position, closestAnchor.position))
            .FirstOrDefault();

        if (closestUnattached != null)
            closestUnattached.Attach(closestAnchor);
    }

    // Detach one rope attached to the closest anchor
    void TryDetachClosestRope()
    {
        Transform closestAnchor = GetClosestAnchorToMouse();
        if (closestAnchor == null) return;

        Rope closestAttached = ropes
            .Where(r => r.IsAttached() && r.GetAnchor() == closestAnchor)
            .OrderBy(r => Vector2.Distance(r.transform.position, closestAnchor.position))
            .FirstOrDefault();

        if (closestAttached != null)
            closestAttached.Detach();
    }

    // Shorten/lengthen all ropes attached to the same anchor
    void HandleRopeLengthAdjustment()
    {
        Transform closestAnchor = GetClosestAnchorToMouse();
        if (closestAnchor == null) return;

        bool shorten = Input.GetKey(KeyCode.W);
        bool lengthen = Input.GetKey(KeyCode.S);

        if (!shorten && !lengthen) return;

        foreach (Rope rope in ropes)
        {
            if (rope.IsAttached() && rope.GetAnchor() == closestAnchor)
            {
                float delta = ropeAdjustSpeed * Time.deltaTime * (lengthen ? 1f : -1f);
                rope.restLength = Mathf.Max(0.5f, rope.restLength + delta);
            }
        }
    }

    // ---------------------------------------------------------------------
    // Find closest anchor near the mouse
    // ---------------------------------------------------------------------
    Transform GetClosestAnchorToMouse()
    {
        Vector2 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        GameObject[] anchors = GameObject.FindGameObjectsWithTag(anchorTag);

        Transform closest = null;
        float closestDist = attachRange;

        foreach (var anchor in anchors)
        {
            float dist = Vector2.Distance(anchor.transform.position, mouseWorld);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest = anchor.transform;
            }
        }

        return closest;
    }

    // ---------------------------------------------------------------------
    // Pendulum-style swinging (unchanged)
    // ---------------------------------------------------------------------
    void ApplySwingForce()
    {
        float horizontalInput = Input.GetAxis("Horizontal");
        if (horizontalInput == 0) return;

        foreach (var rope in ropes)
        {
            if (rope.IsAttached())
            {
                Vector2 anchorPos = rope.GetAnchor().position;
                Vector2 ropeDir = anchorPos - (Vector2)transform.position;
                Vector2 perpendicular = new Vector2(-ropeDir.y, ropeDir.x).normalized;
                rb.AddForce(perpendicular * horizontalInput * swingForce);
            }
        }
    }

    // ---------------------------------------------------------------------
    // Rope distribution (your existing code)
    // ---------------------------------------------------------------------
    void DistributeRopeOffsets()
    {
        if (ropes == null || ropes.Length == 0) return;
        if (headTransform == null)
        {
            Debug.LogWarning("Head transform not assigned in PlayerRopeController!");
            return;
        }

        Vector3 headLocal = transform.InverseTransformPoint(headTransform.position);
        float dynamicWidth = 0.8f;

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
            dynamicWidth = sr.bounds.size.x * widthScale;
        else
            dynamicWidth = widthScale;

        float radius = Mathf.Max(0.01f, dynamicWidth * curveDepthFactor);
        float startAngle = -curveAngle / 2f;
        float endAngle = curveAngle / 2f;

        for (int i = 0; i < ropes.Length; i++)
        {
            float t = ropes.Length == 1 ? 0.5f : (float)i / (ropes.Length - 1);
            float angleDeg = Mathf.Lerp(startAngle, endAngle, t);
            float angle = angleDeg * Mathf.Deg2Rad;

            float x = Mathf.Sin(angle) * radius;
            float y = -Mathf.Cos(angle) * radius;

            Vector3 localOffset = new Vector3(x, headLocal.y - offsetBelowHead + y, 0f);
            ropes[i].Init(transform, rb, localOffset);
        }
    }


    void UpdateAnchorHighlight()
    {
        Transform closestAnchor = GetClosestAnchorToMouse();

        // If new anchor is different from current highlighted one
        if (closestAnchor != highlightedAnchor)
        {
            // Reset previous anchor
            if (highlightedAnchor != null)
            {
                highlightedAnchor.localScale = originalScale;

                if (anchorRenderer != null)
                    anchorRenderer.color = originalColor;
            }

            highlightedAnchor = closestAnchor;

            // Apply highlight to new anchor
            if (highlightedAnchor != null)
            {
                originalScale = highlightedAnchor.localScale;
                highlightedAnchor.localScale = originalScale * highlightScale;

                anchorRenderer = highlightedAnchor.GetComponent<SpriteRenderer>();
                if (anchorRenderer != null)
                {
                    originalColor = anchorRenderer.color;
                    anchorRenderer.color = highlightColor;
                }
            }
        }
    }

void OnDrawGizmos()
{
    if (highlightedAnchor != null)
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(highlightedAnchor.position, 0.2f);
    }
}
}