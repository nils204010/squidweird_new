using UnityEngine;
using UnityEngine.Tilemaps;

public class BirdShit : MonoBehaviour
{
    [Header("Game Over")]
    public GameObject deathCanvas;

    [Header("Spawn & Position")]
    public float spawnOffsetY = -0.3f;
    public float spawnOffsetX = 0f;

    [Header("Despawn")]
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

    // ================= TRIGGER =================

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

    // ================= COLLISION (Tilemap) =================

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.GetComponent<TilemapCollider2D>() != null)
        {
            Destroy(gameObject);
        }
    }

    // ================= HELPERS =================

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
