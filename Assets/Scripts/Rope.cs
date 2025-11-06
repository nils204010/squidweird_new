using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Rope : MonoBehaviour
{
    [Header("References")]
    public Transform player;                 // Player Transform (wird in Controller gesetzt)
    public Rigidbody2D playerRb;             // Player Rigidbody (wird in Controller gesetzt)
    public LineRenderer line;                // LineRenderer (Inspector oder auto)

    [Header("Rope Physics")]
    public float restLength = 3f;            // Ruhe-Länge (bei Attach wird sie gesetzt)
    public float stiffness = 40f;            // Federkonstante (k)
    public float maxTension = 150f;          // wenn überschritten -> Detach/Break
    public float dampingFactor = 0.05f;      // sehr kleiner Dämpfungsfaktor
    

    [Header("Safety")]
    public float maxAllowedLength = 25f;
    public float maxAppliedForce = 800f;

    [Header("Colors")]
    public Color lowTensionColor = Color.green;
    public Color midTensionColor = Color.yellow;
    public Color highTensionColor = Color.red;

    [Header("Visual Offset (local to player)")]
    public Vector3 startOffset = Vector3.zero;  // wird vom Controller gesetzt

    [HideInInspector] public bool isActiveRope = false;

    // intern
    private bool isAttached = false;
    private Transform anchorPoint;
    private float currentTension = 0f;
    private Color currentColor;
    private Vector3 freeEndPos; // Endpunkt, wenn nicht attached
    private Material originalMaterial;

    void Awake()
    {
        if (line == null) line = GetComponent<LineRenderer>();
        if (line == null)
        {
            Debug.LogError($"{name}: LineRenderer fehlt!");
            enabled = false;
            return;
        }

        // Make sure material supports vertex color (fallback)
        if (line.material == null || line.material.shader == null || line.material.shader.name == "Standard")
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null) line.material = new Material(spriteShader);
        }
        originalMaterial = line.material;

        line.positionCount = 2;
        line.useWorldSpace = true;
        line.enabled = true;

        currentColor = lowTensionColor;
    }

    // Called by controller to initialize references and local offset
    public void Init(Transform playerTransform, Rigidbody2D playerRbRef, Vector3 localOffset)
    {
        player = playerTransform;
        playerRb = playerRbRef;
        startOffset = localOffset;

        // parent the rope to the player so its localPosition follows the player
        transform.SetParent(player, worldPositionStays: false);
        transform.localPosition = startOffset;

        // initial free end
        freeEndPos = transform.position + Vector3.down * restLength;
    }

    void FixedUpdate()
    {
        // always update transform to keep start at player's local offset (in case player rotates/moves)
        // (we parented the rope to player, so transform.position updates automatically)

        if (isAttached && anchorPoint != null && player != null && playerRb != null)
            SimulatePhysics();
        else
            SimulateFreeHanging();
    }

    void Update()
    {
        UpdateLine();
    }

    void SimulatePhysics()
    {
        Vector2 ropeStart = transform.position;           // start is this object's world pos
        Vector2 anchorPos = anchorPoint.position;
        Vector2 dir = anchorPos - ropeStart;
        float currentLength = dir.magnitude;

        // safety
        if (currentLength > maxAllowedLength)
        {
            Debug.LogWarning($"{name}: Seil zu lang ({currentLength}); löse automatisch.");
            Detach();
            return;
        }

        if (currentLength > restLength)
        {
            float extension = currentLength - restLength;
            currentTension = stiffness * extension;
            currentTension = Mathf.Min(currentTension, maxTension * 1.2f);

            float appliedMag = Mathf.Min(currentTension, maxAppliedForce);
            Vector2 force = dir.normalized * appliedMag;

            // Apply force to player (from rope start direction). Using AddForce is fine.
            // Option: Use AddForceAtPosition for torque effects: playerRb.AddForceAtPosition(force, ropeStart);
            playerRb.AddForce(force);

            // slight damping to avoid instant kill at bottom
            Vector2 damping = -playerRb.linearVelocity * dampingFactor;
            playerRb.AddForce(damping);

            // compute color
            float t = Mathf.Clamp01(currentTension / maxTension);
            if (t < 0.5f)
                currentColor = Color.Lerp(lowTensionColor, midTensionColor, t * 2f);
            else
                currentColor = Color.Lerp(midTensionColor, highTensionColor, (t - 0.5f) * 2f);

            // break
            if (currentTension >= maxTension)
            {
                Debug.Log($"{name}: Seil gerissen (Tension {currentTension})");
                Detach();
                return;
            }
        }
        else
        {
            currentTension = 0f;
            currentColor = lowTensionColor;
        }

        // safety check rb values
        if (float.IsNaN(playerRb.linearVelocity.x) || float.IsNaN(playerRb.linearVelocity.y)
            || float.IsInfinity(playerRb.linearVelocity.x) || float.IsInfinity(playerRb.linearVelocity.y))
        {
            Debug.LogError($"{name}: invalid player velocity detected -> Detach to recover.");
            Detach();
            return;
        }
    }

    void SimulateFreeHanging()
    {
        // When not attached, the rope end should hang below its start (rope transform)
        Vector3 target = transform.position + transform.TransformDirection(Vector3.down) * restLength;
        freeEndPos = Vector3.Lerp(freeEndPos, target, Time.fixedDeltaTime * 6f);
        // color slack
        currentTension = 0f;
        currentColor = lowTensionColor;
    }

    void UpdateLine()
{
    Vector3 startPos = transform.position;
    Vector3 endPos = isAttached && anchorPoint != null ? anchorPoint.position : freeEndPos;

    line.SetPosition(0, startPos);
    line.SetPosition(1, endPos);

    // Grundfarbe (Spannung)
    ApplyColor(currentColor);

    // Highlight für aktive Rope
    if (isActiveRope)
    {
        float pulse = 0.5f + Mathf.PingPong(Time.time * 3f, 0.5f); // schneller
        Color glow = Color.Lerp(currentColor, Color.white, pulse * 0.8f); // stärker
        float widthPulse = 0.05f + 0.03f * pulse;
        line.startWidth = widthPulse;
        line.endWidth = widthPulse;

        line.startColor = glow;
        line.endColor = glow;

        if (line.material != null && line.material.HasProperty("_Color"))
            line.material.color = glow * 3f; // richtig starkes Leuchten
    }
}

    void ApplyColor(Color c)
    {
        if (line == null) return;

        line.startColor = c;
        line.endColor = c;

        if (line.material != null && line.material.HasProperty("_Color"))
            line.material.color = c;
    }

    // public API
    public void Attach(Transform anchor)
    {
        if (anchor == null) return;
        anchorPoint = anchor;
        isAttached = true;

        // set rest length to current distance from rope start to avoid snap spike
        restLength = Vector2.Distance(transform.position, anchorPoint.position);

        // set free end to anchor for stable visuals
        freeEndPos = anchorPoint.position;
    }

    public void Detach()
    {
        isAttached = false;
        anchorPoint = null;

        // set free end to hang below start
        freeEndPos = transform.position + transform.TransformDirection(Vector3.down) * restLength;
    }

    public bool IsAttached() => isAttached;
    public Transform GetAnchor() => anchorPoint;
}