using UnityEngine;

public class DestructibleWall2D : MonoBehaviour
{
    [Header("Speed required to destroy")]
    public float destructionThreshold = 8f;

    [Header("Optional Particle Effect")]
    public GameObject destroyEffect;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Rigidbody2D rb = collision.rigidbody;

        // Check, if the colliding object has a Rigidbody2D
        if (rb != null)
        {
            float impactSpeed = rb.linearVelocity.magnitude;

            // If player's speed exceeds the threshold, destroy the wall
            if (impactSpeed >= destructionThreshold)
            {
                DestroyWall();
            }
        }
    }

    private void DestroyWall()
    {
        if (destroyEffect != null)
        {
            Instantiate(destroyEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
