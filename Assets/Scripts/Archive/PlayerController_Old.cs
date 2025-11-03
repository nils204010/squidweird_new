using UnityEngine;

public class PlayerRopeController_Old : MonoBehaviour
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

    [Header("Beard")]
    [SerializeField] private Transform headTransform;      // Dein HeadPoint (im Inspector zuweisen)
    [SerializeField] public float widthScale = 1.2f;      // Breite relativ zur Sprite-Breite
    [SerializeField] private float offsetBelowHead = 0.15f; // positive Zahl = wie viele Units unter dem Kopf die Seile sitzen
    [SerializeField] private float curveAngle = 60f;      // Gesamtwinkel der Kurve in Grad (z.B. 60)
    [SerializeField] private float curveDepthFactor = 0.35f; 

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
    if (headTransform == null)
    {
        Debug.LogWarning("Head transform not assigned in PlayerRopeController!");
        return;
    }

    // berechne Kopf-Position im lokalen Raum des Players (lokale Basis)
    Vector3 headLocal = transform.InverseTransformPoint(headTransform.position);

    // dynamische Breite: falls ein SpriteRenderer vorhanden ist, orientieren wir uns daran
    float dynamicWidth = 0.8f; // fallback
    SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
    if (sr != null)
    {
        // bounds.size.x ist in Weltkoordinaten; in lokalen Einheiten bleibt das ok, da wir lokal arbeiten
        dynamicWidth = sr.bounds.size.x * widthScale;
    }
    else
    {
        // falls kein Sprite vorhanden, nutze widthScale direkt (tuneable)
        dynamicWidth = widthScale;
    }

    // radius/tiefe der Kurve; kleiner Faktor sorgt dafür, dass die Kurve nicht zu tief hängt
    float radius = Mathf.Max(0.01f, dynamicWidth * curveDepthFactor);

    // Winkelbereich (in Radiant)
    float startAngle = -curveAngle / 2f;
    float endAngle = curveAngle / 2f;

    for (int i = 0; i < ropes.Length; i++)
    {
        float t = ropes.Length == 1 ? 0.5f : (float)i / (ropes.Length - 1);
        float angleDeg = Mathf.Lerp(startAngle, endAngle, t);
        float angle = angleDeg * Mathf.Deg2Rad;

        // berechne Offset relativ zur Kopf-Position (lokalraum)
        float x = Mathf.Sin(angle) * radius;
        float y = -Mathf.Cos(angle) * radius; // negative y -> unterhalb des Kopfes

        // Wir möchten die Seile um einen festen Betrag unterhalb des Kopfes platzieren:
        Vector3 localOffset = new Vector3(x, headLocal.y - offsetBelowHead + y, 0f);

        // initialisiere/parent die Rope an den Player mit diesem lokalen Offset
        ropes[i].Init(transform, rb, localOffset);

        // Sicherstellen, dass LineRenderer gesetzt ist
        if (ropes[i].line == null)
            ropes[i].line = ropes[i].GetComponent<LineRenderer>();
    }
}
}