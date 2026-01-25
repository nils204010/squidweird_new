using UnityEngine;
using System.Collections;

public class Bird : MonoBehaviour
{
    [Header("Movement")]
    public float minSpeed = 3f;
    public float maxSpeed = 6f;

    [Header("Territory")]
    public Transform startPoint;
    public Transform endPoint;

    [Header("Pause & Randomness")]
    public float minPauseTime = 0.5f;
    public float maxPauseTime = 2f;
    public float pauseChance = 0.01f;
    [Range(0f, 1f)]
    public float randomTurnChance = 0.3f; 

    [Header("Warning (At Player)")]
    public GameObject warningSpritePrefab;
    public Transform player; 
    public float warningDisappearDistance = 1.0f; 
    public float warningPlayerOffsetX = 0f; 

    [Header("Shit & Feedback")]
    public GameObject shitPrefab;
    public GameObject deathCanvas;

    [Header("Despawn")]
    public GameObject despawnTriggerObject;

    [Header("Activation")]
    public bool startActive = false;

    // --- Interne Variablen ---
    private float currentSpeed;
    private int direction;
    private bool isPaused;
    private bool isActive;
    private bool enteredTerritory;
    private bool warningShown;

    private float minX;
    private float maxX;
    private float nextDirectionChangeTime;
    private Camera cam;

    void Start()
    {
        isActive = startActive;
        currentSpeed = Random.Range(minSpeed, maxSpeed);
        cam = Camera.main;

        if (startPoint != null && endPoint != null)
        {
            minX = Mathf.Min(startPoint.position.x, endPoint.position.x);
            maxX = Mathf.Max(startPoint.position.x, endPoint.position.x);
        }

        // Start-Richtung: Fliege dorthin, wo das Territorium liegt
        if (transform.position.x < minX) direction = 1;
        else if (transform.position.x > maxX) direction = -1;
        else direction = Random.value < 0.5f ? 1 : -1;

        UpdateFlip();
        SetNextRandomTurnTime();
    }

    void Update()
    {
        if (!isActive || isPaused) return;

        // Bewegung nur auf der X-Achse
        transform.position += Vector3.right * direction * currentSpeed * Time.deltaTime;

        if (!enteredTerritory)
        {
            CheckEnteringTerritory();
            CheckWarningTrigger();
        }
        else
        {
            HandlePatrolLogic();
        }
    }

    private void CheckEnteringTerritory()
    {
        if (transform.position.x >= minX && transform.position.x <= maxX)
        {
            enteredTerritory = true;
        }
    }

    private void HandlePatrolLogic()
    {
        // Wenden an den harten Grenzen
        if (direction == 1 && transform.position.x >= maxX)
        {
            ChangeDirection(-1);
        }
        else if (direction == -1 && transform.position.x <= minX)
        {
            ChangeDirection(1);
        }

        // Zufälliges Umdrehen zwischendurch
        if (Time.time >= nextDirectionChangeTime)
        {
            if (Random.value < randomTurnChance)
            {
                ChangeDirection(direction * -1);
            }
            SetNextRandomTurnTime();
        }

        // Pause zum Kacken
        if (Random.value < pauseChance)
        {
            StartCoroutine(PauseRoutine());
        }
    }

    private void CheckWarningTrigger()
    {
        if (warningShown || warningSpritePrefab == null || cam == null || player == null) return;

        float targetEdge = (direction > 0) ? minX : maxX;
        Vector3 viewPos = cam.WorldToViewportPoint(new Vector3(targetEdge, transform.position.y, 0f));

        if (viewPos.x > 0f && viewPos.x < 1f)
        {
            warningShown = true;
            StartCoroutine(ShowWarningRoutine());
        }
    }

    IEnumerator ShowWarningRoutine()
    {
        GameObject w = Instantiate(warningSpritePrefab);
        while (w != null && player != null)
        {
            // Warnung klebt am Player (X) und Möwe (Y)
            w.transform.position = new Vector3(player.position.x + warningPlayerOffsetX, transform.position.y, 0f);

            if (Mathf.Abs(transform.position.x - w.transform.position.x) < warningDisappearDistance)
                break;

            yield return null;
        }
        if (w != null) Destroy(w);
    }

    private void ChangeDirection(int newDir)
    {
        direction = newDir;
        currentSpeed = Random.Range(minSpeed, maxSpeed); 
        UpdateFlip();
    }

    private void SetNextRandomTurnTime()
    {
        nextDirectionChangeTime = Time.time + Random.Range(2f, 6f);
    }

    private void UpdateFlip()
    {
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * direction;
        transform.localScale = s;
    }

    public void Activate() => isActive = true;

    IEnumerator PauseRoutine()
    {
        isPaused = true;
        SpawnShit();
        yield return new WaitForSeconds(Random.Range(minPauseTime, maxPauseTime));
        isPaused = false;
    }

    void SpawnShit()
    {
        if (shitPrefab == null) return;
        GameObject s = Instantiate(shitPrefab, transform.position, Quaternion.identity);
        if (s.GetComponent<BirdShit>() != null) s.GetComponent<BirdShit>().deathCanvas = deathCanvas;
        if (SFXManager.instance != null) SFXManager.instance.PlaySeagullShitSound(s.transform, 0.5f);
    }

    // ------------------ KOLLISIONEN (Inkl. Barthaar-Logik) ------------------
    void OnTriggerEnter2D(Collider2D col)
    {
        // 1. Barthaar-Strähnen reißen lassen
        BeardSegmentProxy proxy = col.GetComponent<BeardSegmentProxy>();
        if (proxy != null)
        {
            proxy.Break();
            return;
        }

        // 2. Despawn bei Trigger-Objekt
        if (despawnTriggerObject != null && col.gameObject == despawnTriggerObject)
        {
            Destroy(gameObject);
            return;
        }

        // 3. Player Game Over
        if (col.CompareTag("Player"))
        {
            if (SFXManager.instance != null) SFXManager.instance.PlayShitSplashSound(transform, 0.5f);
            TriggerGameOver();
        }
    }

    void TriggerGameOver()
    {
        if (deathCanvas != null) deathCanvas.SetActive(true);
        Time.timeScale = 0f;
    }
}