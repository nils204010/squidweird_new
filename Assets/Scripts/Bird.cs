using UnityEngine;
using System.Collections;

public class Bird : MonoBehaviour
{
    [Header("Movement")]
    public float minSpeed = 2f;
    public float maxSpeed = 5f;

    [Header("Territory")]
    public Transform startPoint;
    public Transform endPoint;

    [Header("Activation")]
    public Transform activationTriggerX;   // Leeres GameObject
    public Transform player;

    [Header("Follow Player")]
    public bool followPlayer = false;
    public float followTolerance = 10f;

    [Header("Pause")]
    public float minPauseTime = 0.5f;
    public float maxPauseTime = 2f;
    public float pauseChance = 0.01f;

    [Header("Warning")]
    public GameObject warningSpritePrefab;
    public float warningDuration = 0.3f;
    public float warningScreenOffset = 0.5f;
    [Range(0f, 0.5f)]
    public float warningScreenInset = 0.15f; 
    public float warningDisappearDistance = 0.3f; 
    public float warningPlayerOffsetX = 0f; 



    [Header("Shit")]
    public GameObject shitPrefab;

    [Header("Game Over")]
    public GameObject deathCanvas;

    [Header("Despawn On Hit")]
    public GameObject despawnTriggerObject;

    float speed;
    int direction;
    bool isPaused;
    bool isActive = false;
    bool enteredTerritory = false;
    bool warningShown = false;

    float minX;
    float maxX;

    Camera cam;

    void Start()
    {
        speed = Random.Range(minSpeed, maxSpeed);
        cam = Camera.main;

        minX = Mathf.Min(startPoint.position.x, endPoint.position.x);
        maxX = Mathf.Max(startPoint.position.x, endPoint.position.x);

        // Richtung INS Territorium
        if (transform.position.x < minX)
            direction = 1;
        else if (transform.position.x > maxX)
            direction = -1;
        else
            direction = Random.value < 0.5f ? 1 : -1;

        UpdateFlip();

        if (activationTriggerX == null)
            isActive = true;
    }


    void Update()
    {
        if (!isActive)
        {
            CheckActivation();
            return;
        }

        if (!enteredTerritory)
        {
            MoveIntoTerritory();
            return;
        }

        if (isPaused) return;

        if (followPlayer && player != null)
            FollowPlayer();
        else
            MoveOnPath();

        if (Random.value < pauseChance)
            StartCoroutine(PauseRoutine());
    }

    void CheckActivation()
    {
        if (player == null || activationTriggerX == null) return;

        if (player.position.x >= activationTriggerX.position.x)
            isActive = true;
    }

    void MoveIntoTerritory()
    {
        transform.position += Vector3.right * direction * speed * Time.deltaTime;

        CheckWarning();

        if (transform.position.x >= minX && transform.position.x <= maxX)
        {
            enteredTerritory = true;
            direction = Random.value < 0.5f ? 1 : -1;
            UpdateFlip();
        }
    }

    void CheckWarning()
    {
        if (warningShown || warningSpritePrefab == null || cam == null)
            return;

        float edgeX = direction > 0 ? minX : maxX;

        Vector3 viewportPos = cam.WorldToViewportPoint(
            new Vector3(edgeX, transform.position.y, 0f)
        );

        // Noch außerhalb des Screens?
        if (viewportPos.x > 0f && viewportPos.x < 1f)
        {
            warningShown = true;
            StartCoroutine(ShowWarning());
            Debug.Log("Warning triggered");

        }
    }


    IEnumerator ShowWarning()
    {
        GameObject w = Instantiate(warningSpritePrefab);

        SpriteRenderer sr = w.GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.sortingOrder = 100;

        while (true)
        {
            if (player == null)
                break;

            float screenX = direction > 0
                ? warningScreenInset
                : 1f - warningScreenInset;

            float birdViewportY =
                cam.WorldToViewportPoint(transform.position).y;


            Vector3 viewportPos = new Vector3(
                screenX,
                birdViewportY,
                cam.nearClipPlane
            );

            Vector3 worldPos = cam.ViewportToWorldPoint(viewportPos);
            worldPos.z = 0f;

            // 🔒 Hält konstanten Welt-Abstand zum Player
            worldPos.x = player.position.x + warningPlayerOffsetX;

            w.transform.position = worldPos;

            // ❌ Verschwinden kurz vor Treffpunkt
            float distance = Mathf.Abs(transform.position.x - w.transform.position.x);
            if (distance <= warningDisappearDistance)
                break;

            yield return null;
        }

        Destroy(w);
    }




    void MoveOnPath()
    {
        transform.position += Vector3.right * direction * speed * Time.deltaTime;

        if (transform.position.x <= minX)
            SetDirection(1);

        if (transform.position.x >= maxX)
            SetDirection(-1);
    }

    void FollowPlayer()
    {
        float delta = player.position.x - transform.position.x;

        if (Mathf.Abs(delta) <= followTolerance)
            return;

        SetDirection(delta > 0 ? 1 : -1);
        transform.position += Vector3.right * direction * speed * Time.deltaTime;
    }

    void SetDirection(int dir)
    {
        if (direction == dir) return;
        direction = dir;
        UpdateFlip();
    }

    void UpdateFlip()
    {
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;
        transform.localScale = scale;
    }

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

        BirdShit shit = shitPrefab.GetComponent<BirdShit>();
        Vector3 pos = transform.position;

        if (shit != null)
        {
            pos.x += shit.spawnOffsetX;
            pos.y += shit.spawnOffsetY;
        }

        GameObject s = Instantiate(shitPrefab, pos, Quaternion.identity);

        if (shit != null)
            s.GetComponent<BirdShit>().deathCanvas = deathCanvas;

        SFXManager.instance.PlaySeagullShitSound(s.transform, 0.5f);
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        // ✂️ Strähnen durchschneiden
        BeardSegmentProxy proxy = col.GetComponent<BeardSegmentProxy>();
        if (proxy != null)
        {
            proxy.Break();
            return;
        }

        // 🗑️ Optionaler Despawn-Trigger
        if (despawnTriggerObject != null && col.gameObject == despawnTriggerObject)
        {
            Destroy(gameObject);
            return;
        }

        // 💀 Player getroffen
        if (col.CompareTag("Player"))
        {
            SFXManager.instance.PlayShitSplashSound(proxy.transform, 0.5f);
            TriggerGameOver();
        }
    }


    void TriggerGameOver()
    {
        if (deathCanvas != null)
            deathCanvas.SetActive(true);

        Time.timeScale = 0f;
    }
}
