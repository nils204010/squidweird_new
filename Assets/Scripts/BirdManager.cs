using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BirdManager : MonoBehaviour
{
    [Header("Bird Settings")]
    public GameObject birdPrefab;         // Prefab mit Bird-Script + Collider + Sprite
    public int maxActiveBirds = 1;
    public float spawnPaddingX = 1f;      // Spawn leicht außerhalb des Bildschirms
    public float upperScreenFraction = 5f / 6f;
    public float minSpeed = 2f;
    public float maxSpeed = 5f;
    public float minPause = 0.5f;
    public float maxPause = 2f;

    [Header("References")]
    public Camera mainCam;
    public GameObject deathCanvas;        // Level-Ende Canvas
    public LayerMask beardLayer;
    public string playerTag = "Player";

    private List<GameObject> activeBirds = new List<GameObject>();

    private void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            if (activeBirds.Count < maxActiveBirds)
            {
                SpawnBird();
            }
            yield return new WaitForSeconds(1f); // alle 1 Sek prüfen
        }
    }

    private void SpawnBird()
    {
        float camHeight = 2f * mainCam.orthographicSize;
        float camWidth = camHeight * mainCam.aspect;

        // Richtung zufällig
        int direction = Random.value > 0.5f ? 1 : -1;

        // Spawn X außerhalb des Screens
        float spawnX = mainCam.transform.position.x + direction * (camWidth / 2f + spawnPaddingX);

        // Spawn Y zufällig im oberen 5/6 des Bildschirms
        float spawnY = Random.Range(mainCam.transform.position.y, mainCam.transform.position.y + camHeight * upperScreenFraction);

        Vector3 spawnPos = new Vector3(spawnX, spawnY, 0f);

        GameObject birdObj = Instantiate(birdPrefab, spawnPos, Quaternion.identity);
        birdObj.transform.localScale = new Vector3(direction, 1f, 1f); // flip je nach Richtung

        // Bird-Script Parameter setzen
        Bird birdScript = birdObj.GetComponent<Bird>();
        if (birdScript != null)
        {
            birdScript.minSpeed = minSpeed;
            birdScript.maxSpeed = maxSpeed;
            birdScript.minPause = minPause;
            birdScript.maxPause = maxPause;
            birdScript.mainCam = mainCam;
            birdScript.deathCanvas = deathCanvas;
            birdScript.beardLayer = beardLayer;
            birdScript.playerTag = playerTag;
            birdScript.direction = direction;
        }

        activeBirds.Add(birdObj);

        // Aufräumen wenn Bird unsichtbar wird
        birdObj.AddComponent<BirdDestroyHandler>().Init(this);
    }

    public void RemoveBird(GameObject bird)
    {
        if (activeBirds.Contains(bird))
            activeBirds.Remove(bird);
    }
}

// Hilfsklasse, die BirdManager informiert, wenn Bird zerstört wird
public class BirdDestroyHandler : MonoBehaviour
{
    private BirdManager manager;

    public void Init(BirdManager manager)
    {
        this.manager = manager;
    }

    private void OnBecameInvisible()
    {
        manager.RemoveBird(gameObject);
        Destroy(gameObject);
    }
}
