using UnityEngine;

public class DestructibleWall2D_Fragments : MonoBehaviour
{
    [Header("Min. speed needed to break the wall")]
    public float destructionThreshold = 8f;

    [Header("Prefab with fragments")]
    public GameObject fragmentsPrefab;

    [Header("Force applied to fragments")]
    public float explosionForce = 100f;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Rigidbody2D rb = collision.rigidbody;

        if (rb != null && rb.linearVelocity.magnitude >= destructionThreshold)
        {
            BreakWall();
        }
    }

    private void BreakWall()
    {
        // Create Prefab with fragments
        GameObject fragments = Instantiate(fragmentsPrefab, transform.position, Quaternion.identity);

        // give each fragment a force away from the center
        foreach (Rigidbody2D rb in fragments.GetComponentsInChildren<Rigidbody2D>())
        {
            Vector2 randomDirection = Random.insideUnitCircle.normalized;
            rb.AddForce(randomDirection * explosionForce);
        }

        Destroy(gameObject); // destroy the original wall
    }
}
