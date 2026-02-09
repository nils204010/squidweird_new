using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Switch : MonoBehaviour
{
    public Vector2 railDirection = Vector2.right; // Bewegungsrichtung
    public float minDistance = 0f;
    public float maxDistance = 2f;

    public float snapThreshold = 0.2f; // Wann er einrastet

    private Rigidbody2D rb;
    private Vector2 startPosition;

    public bool isOn = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f; // keine Gravitation
        startPosition = rb.position;

        railDirection.Normalize();
    }

    void FixedUpdate()
    {
        // Geschwindigkeit auf Schienenrichtung projizieren
        Vector2 projectedVel = Vector2.Dot(rb.linearVelocity, railDirection) * railDirection;
        rb.linearVelocity = projectedVel;

        // Position entlang der Schiene berechnen
        Vector2 offset = rb.position - startPosition;
        float distance = Vector2.Dot(offset, railDirection);

        // Begrenzen
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        Vector2 targetPos = startPosition + railDirection * distance;
        rb.MovePosition(targetPos);

        // Snap / Schaltlogik
        float normalized = Mathf.InverseLerp(minDistance, maxDistance, distance);

        bool newState = normalized > 0.5f;

        if (newState != isOn)
        {
            isOn = newState;
            OnSwitchChanged(isOn);
        }
    }

    void OnSwitchChanged(bool state)
    {
        Debug.Log("Switch ist jetzt: " + (state ? "AN" : "AUS"));
    }
}