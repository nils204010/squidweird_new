using UnityEngine;

public class BirdShit : MonoBehaviour
{
    [Header("Game Over")]
    public GameObject deathCanvas;

    [Header("Spawn & Position")]
    [Tooltip("Vertikaler Offset unterhalb des Birds beim Spawnen")]
    public float spawnOffsetY = -0.3f;

    [Tooltip("Horizontaler Offset relativ zum Bird beim Spawnen")]
    public float spawnOffsetX = 0f;

    [Header("Despawn")]
    [Tooltip("Zusatz-Offset unterhalb des Bildschirms, wann das Objekt zerstört wird")]
    public float despawnOffset = 2f;

    private Rigidbody2D rb;
    private Camera cam;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cam = Camera.main;
    }

    void Update()
    {
        CheckDespawn();
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (col.CompareTag("Player"))
        {
            TriggerGameOver();
            Destroy(gameObject);
            return;
        }

        BeardSegmentProxy proxy = col.GetComponent<BeardSegmentProxy>();
        if (proxy != null)
        {
            proxy.Break();
            Destroy(gameObject);
        }
    }

    void TriggerGameOver()
    {
        if (deathCanvas != null)
            deathCanvas.SetActive(true);

        Time.timeScale = 0f;
    }

    void CheckDespawn()
    {
        float bottom = cam.transform.position.y - cam.orthographicSize - despawnOffset;

        if (transform.position.y < bottom)
            Destroy(gameObject);
    }
}
