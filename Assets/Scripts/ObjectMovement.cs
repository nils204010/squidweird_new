using UnityEngine;

public class ObjectMovement : MonoBehaviour
{
    [Header("Horizontal Movement")]
    public bool moveX = true;
    public float xRange = 1f;
    public float xSpeed = 1f;

    [Header("Vertical Movement")]
    public bool moveY = false;
    public float yRange = 1f;
    public float ySpeed = 1f;

    [Header("Circular Movement")]
    public bool circular = false;
    public float circleRadius = 1f;
    public float circleSpeed = 1f;

    [Header("Rotational Movement")]
    public bool rotateObject = false;
    public float rotationSpeed = 90f;     // degrees per second
    public Vector3 rotationAxis = Vector3.forward;

    private Vector2 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        Vector2 newPos = startPos;

        if (moveX)
            newPos.x += Mathf.Sin(Time.time * xSpeed) * xRange;

        if (moveY)
            newPos.y += Mathf.Sin(Time.time * ySpeed) * yRange;

        if (circular)
        {
            float angle = Time.time * circleSpeed;
            newPos = startPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * circleRadius;
        }

        // Apply movement
        transform.position = newPos;

        // Apply rotation
        if (rotateObject)
        {
            transform.Rotate(rotationAxis * rotationSpeed * Time.deltaTime);
        }
    }
}