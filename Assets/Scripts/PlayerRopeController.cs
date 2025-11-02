using UnityEngine;

public class PlayerRopeController : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public Rope[] ropes;

    [Header("Swinging")]
    public float swingForce = 5f;
    public float ropeAdjustSpeed = 4f;
    public float attachRange = 8f;
    public string anchorTag = "AnchorPoint";

    private Rigidbody2D rb;
    private Rope activeRope;

    void Start()
{
    rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;


    // Falls ropes nicht manuell zugewiesen sind, suche alle Rope-Komponenten, die Child-Objekte sind
    if (ropes == null || ropes.Length == 0)
        ropes = GetComponentsInChildren<Rope>(includeInactive: true);

    // Ensure main camera set
    if (mainCamera == null)
        mainCamera = Camera.main;

    // Verteilt die Seilstartpunkte um den Spieler und initialisiert die Ropes
    DistributeRopeOffsets();
}

    void Update()
    {
        HandleActiveRopeSelection();
        HandleInput();
        HandleRopeAdjustment();
    }

    void FixedUpdate()
    {
        ApplySwingForce();
    }

    // ---------------------------------------------------------------------
    // Rope Selection (closest to mouse)
    // ---------------------------------------------------------------------
    void HandleActiveRopeSelection()
    {
        if (ropes.Length == 0) return;

        Vector2 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        float closestDist = Mathf.Infinity;
        Rope closest = null;

        foreach (var rope in ropes)
        {
            rope.isActiveRope = (rope == activeRope);
            float dist = Vector2.Distance(rope.transform.position, mouseWorld);
            if (dist < closestDist)
            {
                closest = rope;
                closestDist = dist;
            }
        }

        activeRope = closest;
    }

    // ---------------------------------------------------------------------
    // Input handling (LMB attach, RMB detach)
    // ---------------------------------------------------------------------
    void HandleInput()
    {
        // LEFT CLICK → attach nearest unattached rope
        if (Input.GetMouseButtonDown(0))
        {
            Rope targetRope = FindClosestRope(false); // unattached
            if (targetRope != null)
            {
                TryAttachRope(targetRope);
            }
        }

        // RIGHT CLICK → detach nearest attached rope
        if (Input.GetMouseButtonDown(1))
        {
            Rope targetRope = FindClosestRope(true); // attached
            if (targetRope != null)
            {
                targetRope.Detach();
            }
        }
    }

    // ---------------------------------------------------------------------
    // Finds closest rope to cursor depending on attachment state
    // ---------------------------------------------------------------------
    Rope FindClosestRope(bool onlyAttached)
    {
        Vector2 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Rope closest = null;
        float closestDist = Mathf.Infinity;

        foreach (var rope in ropes)
        {
            if (onlyAttached && !rope.IsAttached()) continue;
            if (!onlyAttached && rope.IsAttached()) continue;

            float dist = Vector2.Distance(rope.transform.position, mouseWorld);
            if (dist < closestDist)
            {
                closest = rope;
                closestDist = dist;
            }
        }

        return closest;
    }

    // ---------------------------------------------------------------------
    // Try attaching a rope to nearest anchor near the cursor
    // ---------------------------------------------------------------------
    void TryAttachRope(Rope rope)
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
                closestDist = dist;
                closestAnchor = anchor.transform;
            }
        }

        if (closestAnchor != null)
        {
            rope.Attach(closestAnchor);
        }
    }

    // ---------------------------------------------------------------------
    // Rope length adjustment (only works for attached rope)
    // ---------------------------------------------------------------------
    void HandleRopeAdjustment()
    {
        if (activeRope == null || !activeRope.IsAttached()) return;

        if (Input.GetKey(KeyCode.W))
            activeRope.restLength -= ropeAdjustSpeed * Time.deltaTime;
        else if (Input.GetKey(KeyCode.S))
            activeRope.restLength += ropeAdjustSpeed * Time.deltaTime;

        activeRope.restLength = Mathf.Max(activeRope.restLength, 0.5f);
    }

    // ---------------------------------------------------------------------
    // Pendulum-style swing force (all attached ropes influence player)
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
    // Optional debug visualization
    // ---------------------------------------------------------------------
    void OnDrawGizmos()
    {
        if (mainCamera == null) return;

        Vector2 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(mouseWorld, 0.25f);

        if (activeRope != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(activeRope.transform.position, 0.25f);
        }
    }

    void DistributeRopeOffsets()
{
    if (ropes == null || ropes.Length == 0) return;

    float baseRadius = 0.22f;   // Abstand vom Spieler-Mittelpunkt
    float downBias = -0.12f;    // leicht nach unten

    for (int i = 0; i < ropes.Length; i++)
    {
        float angle = (360f / ropes.Length) * i;
        float rad = angle * Mathf.Deg2Rad;

        // kleine Zufallsabweichung, damit's nicht perfekt symmetrisch ist
        float rx = Random.Range(-0.03f, 0.03f);
        float ry = Random.Range(-0.03f, 0.03f);

        Vector3 localOffset = new Vector3(
            Mathf.Cos(rad) * baseRadius + rx,
            Mathf.Sin(rad) * baseRadius * 0.5f + downBias + ry,
            0f
        );

        // Initialize each rope: parent it to player and set its local position and references
        ropes[i].Init(transform, rb, localOffset);

        // Ensure the rope has a LineRenderer assigned
        if (ropes[i].line == null)
            ropes[i].line = ropes[i].GetComponent<LineRenderer>();
    }
}
}