using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class WeightButton2D : MonoBehaviour
{
    [Header("Einstellungen")]
    [Tooltip("Wie viel Masse (kg) wird benötigt?")]
    public float requiredMass = 10f;

    [Tooltip("Wie tief geht der Button runter? (Visuals)")]
    public float pressDepth = 0.2f;

    [Tooltip("Wie schnell bewegt sich der Button?")]
    public float moveSpeed = 5f;

    [Header("Events")]
    public UnityEvent OnPressed;
    public UnityEvent OnReleased;

    // Interne Variablen
    private float currentMass = 0f;
    private bool isPressed = false;
    private Vector3 initialPosition;
    private List<Rigidbody2D> objectsOnButton = new List<Rigidbody2D>();

    void Start()
    {
        initialPosition = transform.localPosition;
    }

    void FixedUpdate()
    {
        CalculateTotalMass();
        HandleMovement();
        CheckTrigger();
    }

    void CalculateTotalMass()
    {
        currentMass = 0f;

        // Rückwärts durch die Liste loopen
        for (int i = objectsOnButton.Count - 1; i >= 0; i--)
        {
            if (objectsOnButton[i] == null)
            {
                objectsOnButton.RemoveAt(i);
                continue;
            }
            currentMass += objectsOnButton[i].mass;
        }
    }

    void HandleMovement()
    {
        float pressPercentage = Mathf.Clamp01(currentMass / requiredMass);
        
        // In 2D bewegen wir uns meist auf Y runter. 
        // Falls dein Spiel Top-Down ist (Zelda-Style), ist "unten" vielleicht nicht Y,
        // aber für Platformer (Mario-Style) ist -Vector3.up richtig.
        Vector3 targetPos = initialPosition - (Vector3.up * pressDepth * pressPercentage);

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.fixedDeltaTime * moveSpeed);
    }

    void CheckTrigger()
    {
        bool targetState = currentMass >= requiredMass;

        if (targetState != isPressed)
        {
            isPressed = targetState;
            if (isPressed)
            {
                // Debug.Log("2D Button ausgelöst! Masse: " + currentMass);
                OnPressed.Invoke();
            }
            else
            {
                OnReleased.Invoke();
            }
        }
    }

    // --- 2D Kollisions-Erkennung ---

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Wir schauen uns den Rigidbody des anderen Objekts an
        if (collision.rigidbody != null && !objectsOnButton.Contains(collision.rigidbody))
        {
            objectsOnButton.Add(collision.rigidbody);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody != null && objectsOnButton.Contains(collision.rigidbody))
        {
            objectsOnButton.Remove(collision.rigidbody);
        }
    }
}