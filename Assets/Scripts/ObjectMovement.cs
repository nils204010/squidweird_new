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

        transform.position = newPos;
    }
}