using UnityEngine;
using System.Collections;

public class Bird : MonoBehaviour
{
    [Header("Movement")]
    public float minSpeed = 2f;
    public float maxSpeed = 5f;

    [Header("Pause")]
    public float minPauseTime = 0.5f;
    public float maxPauseTime = 2f;
    public float pauseChance = 0.01f;

    [Header("Shit")]
    public GameObject shitPrefab;
    public float shitOffsetY = -0.3f;

    [Header("References")]
    public GameObject deathCanvas;
    public BirdManager manager;

    private float speed;
    private int direction;
    private bool isPaused = false;
    private Camera cam;

    [Header("Despawn On Hit")]
    public GameObject despawnTriggerObject; // Das Objekt, das den Bird despawnen lässt


    void Start()
    {
        cam = Camera.main;

        speed = Random.Range(minSpeed, maxSpeed);
        direction = Random.value < 0.5f ? -1 : 1;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }

    void Update()
    {
        Move();
        CheckDespawn();
    }

    void Move()
    {
        if (isPaused) return;

        transform.position += Vector3.right * direction * speed * Time.deltaTime;

        if (Random.value < pauseChance)
            StartCoroutine(PauseRoutine());
    }

    IEnumerator PauseRoutine()
    {
        isPaused = true;

        SpawnShit();

        yield return new WaitForSeconds(Random.Range(minPauseTime, maxPauseTime));

        // zufällige Richtungsänderung
        if (Random.value < 0.5f)
        {
            direction *= -1;
            Vector3 scale = transform.localScale;
            scale.x *= -1;
            transform.localScale = scale;
        }

        isPaused = false;
    }

    void SpawnShit()
    {
        if (shitPrefab == null) return;

        Vector3 spawnPos = transform.position;
        BirdShit shitComp = shitPrefab.GetComponent<BirdShit>();

        if (shitComp != null)
        {
            spawnPos.x += shitComp.spawnOffsetX;
            spawnPos.y += shitComp.spawnOffsetY;
        }

        GameObject s = Instantiate(
            shitPrefab,
            spawnPos,
            Quaternion.identity
        );

        if (shitComp != null)
            s.GetComponent<BirdShit>().deathCanvas = deathCanvas;
    }


    void TriggerGameOver()
    {
        if (deathCanvas != null)
            deathCanvas.SetActive(true);

        Time.timeScale = 0f;
    }

    void CheckDespawn()
    {
        float h = cam.orthographicSize * 2f;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;

        if (transform.position.x < c.x - w / 2f - 2f ||
            transform.position.x > c.x + w / 2f + 2f)
        {
            // BirdManager informieren
            if (manager != null)
                manager.BirdDestroyed(this);

            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        // Tentakel
        BeardSegmentProxy proxy = col.GetComponent<BeardSegmentProxy>();
        if (proxy != null)
        {
            proxy.Break();
            if (manager != null)
                manager.BirdDestroyed(this);
            Destroy(gameObject);
            return;
        }

        // Despawn bei Kontakt mit zuweisbarem Objekt
        if (despawnTriggerObject != null && col.gameObject == despawnTriggerObject)
        {
            if (manager != null)
                manager.BirdDestroyed(this);
            Destroy(gameObject);
            return;
        }

        // Player
        if (col.CompareTag("Player"))
        {
            TriggerGameOver();
        }
    }
}
