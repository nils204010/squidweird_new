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
    public float breakTension = 100f;
    public float damping = 5f;

    [Header("Colors")]
    public Color lowTensionColor = Color.green;
    public Color midTensionColor = Color.yellow;
    public Color highTensionColor = Color.red;

    private LineRenderer line;
    private Rigidbody2D playerRb;
    private bool isAttached = false;
    private float currentTension = 0f;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        playerRb = player.GetComponent<Rigidbody2D>();
        line.positionCount = 2;
        line.enabled = false;
    }

    void FixedUpdate()
    {
        if (isAttached && anchorPoint != null)
        {
            ApplyPhysics();
            UpdateLine();
        }
    }

    void ApplyPhysics()
    {
        Vector2 direction = (Vector2)anchorPoint.position - (Vector2)player.position;
        float currentLength = direction.magnitude;

        if (currentLength > restLength)
        {
            float extension = currentLength - restLength;
            currentTension = springConstant * extension;

            // Apply Hooke’s law (F = -k * x)
            Vector2 force = direction.normalized * currentTension;
            playerRb.AddForce(force - playerRb.linearVelocity * damping);

            // Color interpolation
            float t = Mathf.Clamp01(currentTension / breakTension);
            Color ropeColor = Color.Lerp(lowTensionColor, highTensionColor, t);
            line.startColor = ropeColor;
            line.endColor = ropeColor;

            // Break if too tense
            if (currentTension > breakTension)
            {
                Detach();
                Debug.Log($"{name} broke due to tension!");
            }
        }
        else
        {
            // Slack rope → green color
            currentTension = 0f;
            line.startColor = lowTensionColor;
            line.endColor = lowTensionColor;
        }
    }

    void UpdateLine()
    {
        line.enabled = true;
        line.SetPosition(0, player.position);
        line.SetPosition(1, anchorPoint.position);

        
    }

    public void Attach(Transform newAnchor)
    {
        anchorPoint = newAnchor;
        isAttached = true;
        line.enabled = true;
    }

    public void Detach()
    {
        isAttached = false;
        line.enabled = false;
        anchorPoint = null;
    }

    public bool IsAttached() => isAttached;

    public Transform GetAnchor() => anchorPoint;
}