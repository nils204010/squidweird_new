using System.Collections;
using UnityEngine;

public class Bird : MonoBehaviour
{
    [Header("Movement Settings")]
    public float minSpeed = 2f;
    public float maxSpeed = 5f;
    public float minPause = 0.5f;
    public float maxPause = 2f;
    public float horizontalPadding = 1f; // Spawn außerhalb des Screens
    public float upperScreenFraction = 5f / 6f;

    [Header("References")]
    public Camera mainCam;
    public GameObject deathCanvas;      // Canvas für Level-Ende
    public LayerMask beardLayer;        // Tentakel-Layer
    public string playerTag = "Player"; // Player-Tag

    private float speed;
    public int direction = 1;          // 1 = rechts, -1 = links
    private bool isPaused = false;

    private void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        SpawnAtRandomPosition();
        StartCoroutine(PatrolRoutine());
    }

    private void SpawnAtRandomPosition()
    {
        // Richtung zufällig
        direction = Random.value > 0.5f ? 1 : -1;
        speed = Random.Range(minSpeed, maxSpeed);

        float camHeight = 2f * mainCam.orthographicSize;
        float camWidth = camHeight * mainCam.aspect;

        float yMin = mainCam.transform.position.y;
        float yMax = mainCam.transform.position.y + camHeight * upperScreenFraction;

        float spawnY = Random.Range(yMin, yMax);
        float spawnX = mainCam.transform.position.x + direction * (camWidth / 2f + horizontalPadding);

        transform.position = new Vector3(spawnX, spawnY, 0f);
        transform.localScale = new Vector3(direction, 1, 1); // Flip Sprite je nach Richtung
    }

    private IEnumerator PatrolRoutine()
    {
        while (true)
        {
            if (!isPaused)
            {
                transform.Translate(Vector2.right * speed * direction * Time.deltaTime);
            }

            // Zufällige Pause
            if (Random.value < 0.01f) // 1% Chance pro Frame
            {
                float pauseTime = Random.Range(minPause, maxPause);
                StartCoroutine(PauseRoutine(pauseTime));
            }

            yield return null;
        }
    }

    private IEnumerator PauseRoutine(float duration)
    {
        isPaused = true;
        yield return new WaitForSeconds(duration);
        isPaused = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            // Player getroffen → Level-Ende
            if (deathCanvas != null) deathCanvas.SetActive(true);
            Time.timeScale = 0f;
        }
        else if (((1 << other.gameObject.layer) & beardLayer) != 0)
        {
            // Tentakel-Segment getroffen → Riss
            var segment = other.GetComponentInParent<BeardManager.BeardSegment>();
            if (segment != null)
            {
                segment.BreakJoint();
            }
        }
    }
}
