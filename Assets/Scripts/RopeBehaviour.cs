using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class RopeBehavior : MonoBehaviour
{
    [Header("References")]
    public Transform player;           // z.B. dein Ball
    public Transform anchorPoint;      // Zielpunkt des Seils

    [Header("Rope Settings")]
    public float restLength = 5f;      // Länge ohne Spannung
    public float springConstant = 50f; // Federkonstante (k)
    public float breakTension = 100f;  // maximale Kraft bevor Seil reißt
    public float damping = 5f;         // Dämpfung, verhindert Schwingen

    [Header("Color Feedback")]
    public Color lowTensionColor = Color.green;
    public Color midTensionColor = Color.yellow;
    public Color highTensionColor = Color.red;

    private LineRenderer line;
    private Rigidbody playerRb;

    private float currentTension = 0f;
    private bool isAttached = true;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        playerRb = player.GetComponent<Rigidbody>();

        line.positionCount = 2;
        line.startWidth = 0.05f;
        line.endWidth = 0.05f;
    }

    void FixedUpdate()
    {
        if (!isAttached) return;

        Vector3 ropeDir = anchorPoint.position - player.position;
        float currentLength = ropeDir.magnitude;

        // Normale Richtung
        Vector3 ropeDirNormalized = ropeDir.normalized;

        // Wenn Seil länger als Ruhe-Länge → Spannung berechnen
        if (currentLength > restLength)
        {
            float extension = currentLength - restLength;
            currentTension = springConstant * extension;

            // Kraft am Spieler anbringen (entgegengesetzt der Zugrichtung)
            Vector3 force = ropeDirNormalized * currentTension;
            playerRb.AddForce(force - playerRb.linearVelocity * damping);

            // Farbe je nach Spannung
            float tensionPercent = currentTension / breakTension;
            Color ropeColor = Color.Lerp(lowTensionColor, highTensionColor, tensionPercent);
            line.startColor = ropeColor;
            line.endColor = ropeColor;

            // Reißt das Seil?
            if (currentTension >= breakTension)
            {
                BreakRope();
            }
        }
        else
        {
            currentTension = 0f;
            line.startColor = lowTensionColor;
            line.endColor = lowTensionColor;
        }

        // Zeichne das Seil
        line.SetPosition(0, player.position);
        line.SetPosition(1, anchorPoint.position);
    }

    void BreakRope()
    {
        isAttached = false;
        line.enabled = false;
        Debug.Log("Seil ist gerissen!");
    }

    // Optional: Feder-Aufladung (Katapult)
    public void ChargeSpring(float chargeForce)
    {
        // Spieler "zieht" an der Feder – Spannung aufbauen
        restLength = Mathf.Max(0.1f, restLength - chargeForce * Time.fixedDeltaTime);
    }

    // Optional: Feder loslassen
    public void ReleaseSpring()
    {
        // Seil schnellt auf normale Länge zurück → Katapult
        restLength = Mathf.Lerp(restLength, 5f, 0.2f);
    }
}
