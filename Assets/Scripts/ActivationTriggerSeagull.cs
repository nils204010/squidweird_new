using UnityEngine;

public class ActivationTriggerSeagull : MonoBehaviour
{
    [Header("Bird to Activate")]
    public Bird bird;

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (col.CompareTag("Player") && bird != null)
        {
            bird.Activate();
            // Optional: Trigger zerstören, damit er nur einmal feuert
            Destroy(gameObject);
        }
    }
}
