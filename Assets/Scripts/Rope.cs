using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class Rope : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform anchorPoint;

    [Header("Physics Settings")]
    public float restLength = 5f;
    public float springConstant = 40f;
    public float breakTension = 120f;
    public float damping = 0.5f;

    [Header("Safety")]
    public float maxAllowedLength = 25f;
    public float maxAppliedForce = 500f;

    [Header("Colors")]
    public Color lowTensionColor = Color.green;
    public Color highTensionColor = Color.red;
    public Color highlightColor = Color.yellow;

    private LineRenderer line;
    private Rigidbody2D playerRb;
    private bool isAttached = false;
    private float currentTension = 0f;
    private bool isHighlighted = false;
    private bool isRegistered = false;

    void Awake()
    {
        line = GetComponent<LineRenderer>();

        if (line.material == null || !line.material.shader.name.Contains("Sprite"))
        {
            line.material = new Material(Shader.Find("Sprites/Default"));
        }

        line.positionCount = 2;
        line.enabled = false;
    }

    void Start()
    {
        if (player == null)
            player = GameObject.FindWithTag("Player")?.transform;

        if (player != null)
            playerRb = player.GetComponent<Rigidbody2D>();

        // register in manager ONCE
        RegisterRopeIfNeeded();
    }

    void FixedUpdate()
    {
        if (!isAttached || anchorPoint == null || player == null || playerRb == null) return;
        ApplyPhysics();
    }

    void Update()
    {
        if (isAttached && anchorPoint != null)
            UpdateLine();
    }

    void ApplyPhysics()
    {
        Vector2 playerPos = player.position;
        Vector2 anchorPos = anchorPoint.position;
        Vector2 dir = anchorPos - playerPos;
        float currentLength = dir.magnitude;

        if (currentLength > maxAllowedLength)
        {
            Detach();
            return;
        }

        if (currentLength > restLength)
        {
            float extension = currentLength - restLength;
            currentTension = Mathf.Min(springConstant * extension, maxAppliedForce);

            Vector2 force = dir.normalized * currentTension;
            playerRb.AddForce(force);

            playerRb.AddForce(-playerRb.linearVelocity * damping * 0.1f);
        }
        else
        {
            currentTension = 0f;
        }

        if (currentTension >= breakTension)
        {
            Detach();
        }

        UpdateLineColor();
    }

    void UpdateLine()
    {
        if (line == null || player == null || anchorPoint == null) return;

        line.enabled = true;
        line.SetPosition(0, player.position);
        line.SetPosition(1, anchorPoint.position);
        line.startWidth = isHighlighted ? 0.12f : 0.05f;
        line.endWidth = isHighlighted ? 0.12f : 0.05f;
    }

    void UpdateLineColor()
    {
        if (line == null) return;

        Color color = isHighlighted ? highlightColor :
                      Color.Lerp(lowTensionColor, highTensionColor, currentTension / breakTension);

        if (line.material.HasProperty("_Color"))
            line.material.color = color;

        line.startColor = color;
        line.endColor = color;
    }

    public void Attach(Transform newAnchor)
    {
        if (newAnchor == null) return;

        anchorPoint = newAnchor;
        isAttached = true;
        restLength = Vector2.Distance(player.position, anchorPoint.position);
        line.enabled = true;

        // Register in manager
        RegisterRopeIfNeeded();
    }

    public void Detach()
    {
        if (!isAttached) return;

        isAttached = false;
        anchorPoint = null;
        currentTension = 0f;
        line.enabled = false;

        // Unregister and reset flag
        RopeManager.Instance?.UnregisterRope(this);
        isRegistered = false;
    }

    private void RegisterRopeIfNeeded()
    {
        if (!isRegistered)
        {
            RopeManager.Instance?.RegisterRope(this);
            isRegistered = true;
        }
    }

    public bool IsAttached() => isAttached;
    public Transform GetAnchor() => anchorPoint;

    public void SetHighlight(bool state)
    {
        isHighlighted = state;
        UpdateLineColor();
    }
}
