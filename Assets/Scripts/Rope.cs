using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Rope : MonoBehaviour
{
    [Header("References")]
    public Transform player;          // assign in inspector or left null to auto-find
    public Transform anchorPoint;     // becomes non-null when attached

    [Header("Physics Settings")]
    public float restLength = 5f;
    public float springConstant = 40f;
    public float breakTension = 120f;
    public float damping = 0.5f;

    [Header("Safety")]
    public float maxAllowedLength = 25f;   // if rope extends beyond this, auto-detach
    public float maxAppliedForce = 500f;   // clamp forces to avoid NaN/overflow

    [Header("Colors")]
    public Color lowTensionColor = Color.green;
    public Color highTensionColor = Color.red;

    // internals
    private LineRenderer line;
    private Rigidbody2D playerRb;
    private bool isAttached = false;
    private float currentTension = 0f;

    void Awake()
    {
        line = GetComponent<LineRenderer>();

        // ensure material supports vertex color; fallback to Sprites/Default
        if (line.material == null || line.material.shader == null || line.material.shader.name == "Standard")
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
                line.material = new Material(spriteShader);
        }

        line.positionCount = 2;
        line.enabled = false;
    }

    void Start()
    {
        // auto-find player if not set
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (player != null)
        {
            playerRb = player.GetComponent<Rigidbody2D>();
            if (playerRb == null)
                Debug.LogError($"{name} - Player Transform has no Rigidbody2D!");
        }
        else
        {
            Debug.LogError($"{name} - Rope.player is not assigned and no GameObject tagged 'Player' found.");
        }
    }

    void FixedUpdate()
    {
        // only run physics if attached and we have what we need
        if (!isAttached || anchorPoint == null || player == null || playerRb == null) return;

        ApplyPhysics();
    }

    // separate Update for visuals to be smoother
    void Update()
    {
        if (isAttached && anchorPoint != null && line != null)
        {
            UpdateLine();
        }
    }

    void ApplyPhysics()
    {
        Vector2 playerPos = player.position;
        Vector2 anchorPos = anchorPoint.position;
        Vector2 dir = anchorPos - playerPos;
        float currentLength = dir.magnitude;

        // Safety: if length exceeds absolute maximum, detach to avoid blow-up
        if (currentLength > maxAllowedLength)
        {
            Debug.LogWarning($"{name}: currentLength {currentLength} > maxAllowedLength {maxAllowedLength}. Detaching to prevent instability.");
            Detach();
            return;
        }

        if (currentLength > restLength)
        {
            float extension = currentLength - restLength;
            currentTension = springConstant * extension;

            // clamp tension and resulting force
            currentTension = Mathf.Min(currentTension, breakTension * 1.2f);
            float appliedForceMag = Mathf.Min(currentTension, maxAppliedForce);

            Vector2 force = dir.normalized * appliedForceMag;

            // Apply force (avoid heavy positional corrections here)
            playerRb.AddForce(force);

            // optional gentle damping — keep small factor to avoid killing swing
            Vector2 dampingForce = -playerRb.linearVelocity * damping * 0.1f;
            playerRb.AddForce(dampingForce);

            // color interpolation
            float t = Mathf.Clamp01(currentTension / breakTension);
            Color ropeColor = Color.Lerp(lowTensionColor, highTensionColor, t);
            // prefer LineRenderer vertex color if shader supports it, else set material color
            bool shaderSupportsVertexColor = line.material != null && line.material.shader != null && line.material.shader.name == "Sprites/Default";
            if (shaderSupportsVertexColor)
            {
                line.startColor = ropeColor;
                line.endColor = ropeColor;
            }
            else if (line.material != null && line.material.HasProperty("_Color"))
            {
                line.material.color = ropeColor;
            }

            // Break if too tense
            if (currentTension >= breakTension)
            {
                Debug.Log($"{name} broke due to tension ({currentTension} >= {breakTension}).");
                Detach();
                return;
            }
        }
        else
        {
            currentTension = 0f;
            // slack color
            if (line.material != null && line.material.HasProperty("_Color"))
                line.material.color = lowTensionColor;
            line.startColor = lowTensionColor;
            line.endColor = lowTensionColor;
        }

        // final safety: check for NaN or Infinity in rb values after forces
        if (float.IsNaN(playerRb.linearVelocity.x) || float.IsNaN(playerRb.linearVelocity.y) ||
            float.IsInfinity(playerRb.linearVelocity.x) || float.IsInfinity(playerRb.linearVelocity.y))
        {
            Debug.LogError($"{name} detected invalid player velocity after AddForce — detaching rope to recover.");
            Detach();
            return;
        }
    }

    void UpdateLine()
    {
        // additional null checks to avoid NullReferenceException
        if (line == null)
        {
            Debug.LogWarning($"{name}: LineRenderer missing in UpdateLine.");
            return;
        }
        if (player == null)
        {
            Debug.LogWarning($"{name}: player is null in UpdateLine.");
            return;
        }
        if (anchorPoint == null)
        {
            Debug.LogWarning($"{name}: anchorPoint is null in UpdateLine.");
            line.enabled = false;
            return;
        }

        line.enabled = true;
        line.SetPosition(0, player.position);
        line.SetPosition(1, anchorPoint.position);
    }

    public void Attach(Transform newAnchor)
    {
        if (newAnchor == null)
        {
            Debug.LogWarning($"{name}: Attach called with null anchor.");
            return;
        }

        anchorPoint = newAnchor;
        isAttached = true;

        // set restLength to current distance if desired, to avoid instant huge tension
        restLength = Vector2.Distance(player.position, anchorPoint.position);

        // enable visual
        if (line != null) line.enabled = true;
    }

    public void Detach()
    {
        isAttached = false;
        anchorPoint = null;

        if (line != null) line.enabled = false;
    }

    public bool IsAttached() => isAttached;
    public Transform GetAnchor() => anchorPoint;
}