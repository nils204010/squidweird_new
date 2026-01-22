using UnityEngine;
using System.Collections;

public class Bird : MonoBehaviour
{
    [Header("Movement")]
    public float minSpeed = 2f;
    public float maxSpeed = 5f;

    [Header("Path Movement")]
    public Transform startPoint;
    public Transform endPoint;

    [Header("Follow Player")]
    public bool followPlayer = false;
    public Transform player;
    public float followTolerance = 10f;

    [Header("Pause")]
    public float minPauseTime = 0.5f;
    public float maxPauseTime = 2f;
    public float pauseChance = 0.01f;

    [Header("Shit")]
    public GameObject shitPrefab;

    [Header("Game Over")]
    public GameObject deathCanvas;

    [Header("Despawn On Hit")]
    public GameObject despawnTriggerObject;

   

    private float speed;
    private int direction = 1;
    private bool isPaused;

    private float minX;
    private float maxX;

    void Start()
    {
        speed = Random.Range(minSpeed, maxSpeed);

        if (startPoint != null && endPoint != null)
        {
            minX = Mathf.Min(startPoint.position.x, endPoint.position.x);
            maxX = Mathf.Max(startPoint.position.x, endPoint.position.x);

            direction = transform.position.x < maxX ? 1 : -1;
            UpdateFlip();
        }
    }

    void Update()
    {
        if (isPaused) return;

        if (followPlayer && player != null)
            FollowPlayer();
        else
            MoveOnPath();

        if (Random.value < pauseChance)
            StartCoroutine(PauseRoutine());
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

        direction = delta > 0 ? 1 : -1;
        UpdateFlip();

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

        if (!followPlayer && Random.value < 0.5f)
            SetDirection(-direction);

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
        BeardSegmentProxy proxy = col.GetComponent<BeardSegmentProxy>();
        if (proxy != null)
        {
            proxy.Break();
            //Destroy(gameObject);
            SFXManager.instance.PlayShitSplashSound(proxy.transform, 0.5f);
            return;
        }

        if (despawnTriggerObject != null && col.gameObject == despawnTriggerObject)
        {
            //Destroy(gameObject);
            return;
        }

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
