using UnityEngine;

public class LocationSpawner : MonoBehaviour
{
    [Header("Location Settings")]
    [Tooltip("Drag the GameObject here where you want items to appear")]
    public Transform spawnPoint; 

    [Header("Spawn Settings")]
    public Sprite[] availableSprites; 
    public float spawnInterval = 1.0f; 

    [Header("Object Settings")]
    public string targetTag = "Consumable";
    public string targetLayer = "AnchorWithCollision";

    [Header("Physics Settings")]
    public float gravityScale = 1.0f;
    public bool isTrigger = false;

    // Control variables
    private bool _isSpawning = false;
    private float _timer;

    public void Start()
    {
        //StartSpawning();
    }

    private void Update()
    {
        if (!_isSpawning) return;

        _timer += Time.deltaTime;

        if (_timer >= spawnInterval)
        {
            Spawn();
            _timer = 0f;
            Debug.Log("Spawning");

        }
    }

    public void StartSpawning()
    {
        if (_isSpawning) return;

        _isSpawning = true;
        //_timer = 0f; 
    }

    public void StopSpawning()
    {
        _isSpawning = false;
    }

    private void Spawn()
    {
        if (availableSprites.Length == 0) return;

        // 1. Create the new object
        GameObject newObj = new GameObject("Spawned Item");

        // 2. DETERMINE POSITION
        // If you assigned a spawnPoint, use its position. 
        // If you left it empty, use the Spawner script's position.
        if (spawnPoint != null)
        {
            newObj.transform.position = spawnPoint.position;
            newObj.transform.rotation = spawnPoint.rotation;
        }
        else
        {
            newObj.transform.position = transform.position;
            newObj.transform.rotation = transform.rotation;
        }

        // 3. Add Sprite
        SpriteRenderer sr = newObj.AddComponent<SpriteRenderer>();
        sr.sprite = availableSprites[Random.Range(0, availableSprites.Length)];

        // 4. Add Physics (Collider & Rigidbody)
        BoxCollider2D col = newObj.AddComponent<BoxCollider2D>();
        col.isTrigger = isTrigger;

        Rigidbody2D rb = newObj.AddComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;

        // 5. Set Tag & Layer
        try { newObj.tag = targetTag; }
        catch { Debug.LogWarning($"Tag '{targetTag}' not found in Project Settings."); }

        int layerIndex = LayerMask.NameToLayer(targetLayer);
        if (layerIndex != -1) newObj.layer = layerIndex;
    }
}
