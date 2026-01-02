using UnityEngine;

public class BirdManager : MonoBehaviour
{
    [Header("Spawn Settings")]
    public GameObject birdPrefab;
    public GameObject deathCanvas;          // GameOver Canvas
    public int maxBirds = 1;

    [Header("Despawn Settings")]
    public GameObject despawnTriggerObject; // GameObject, das Birds despawnen lässt

    [Header("Spawn Area")]
    public float spawnOffsetX = 2f;
    [Range(0f, 1f)] public float minHeightPercent = 0.16f; // obere 5/6
    [Range(0f, 1f)] public float maxHeightPercent = 1f;

    private int currentBirds = 0;
    private Camera cam;

    void Start()
    {
        cam = Camera.main;
        // initial Birds spawnen
        for (int i = 0; i < maxBirds; i++)
            SpawnBird();
    }

    public void SpawnBird()
    {
        if (currentBirds >= maxBirds) return;

        Vector2 spawnPos = GetSpawnPosition();
        GameObject bObj = Instantiate(birdPrefab, spawnPos, Quaternion.identity);

        Bird b = bObj.GetComponent<Bird>();
        if (b != null)
        {
            b.manager = this;
            b.deathCanvas = deathCanvas;

            // Das Despawn-Objekt weitergeben
            b.despawnTriggerObject = despawnTriggerObject;
        }

        currentBirds++;
    }

    Vector2 GetSpawnPosition()
    {
        float camHeight = cam.orthographicSize * 2f;
        float camWidth = camHeight * cam.aspect;

        bool spawnLeft = Random.value < 0.5f;

        float x = spawnLeft
            ? cam.transform.position.x - camWidth / 2f - spawnOffsetX
            : cam.transform.position.x + camWidth / 2f + spawnOffsetX;

        float yMin = cam.transform.position.y - camHeight / 2f + camHeight * minHeightPercent;
        float yMax = cam.transform.position.y - camHeight / 2f + camHeight * maxHeightPercent;

        float y = Random.Range(yMin, yMax);

        return new Vector2(x, y);
    }

    // Wird von Bird aufgerufen, wenn dieser zerstört wird
    public void BirdDestroyed(Bird bird)
    {
        currentBirds = Mathf.Max(0, currentBirds - 1);
        // sofort neuen Bird spawnen, falls nötig
        SpawnBird();
    }
}
