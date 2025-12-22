using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public Transform player;
    private Vector3 lastCheckpointPosition;

    public Transform levelStartPoint;

    private void Start()
    {
        if (levelStartPoint != null)
            //lastCheckpointPosition = new Vector3(levelStartPoint.position.x, levelStartPoint.position.y, player.position.z);
            lastCheckpointPosition = new Vector3(1f, 3f, 0);
        else
            lastCheckpointPosition = player.position;
        
        Debug.Log("Initial LastCheckpointPosition: " + lastCheckpointPosition);
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SetCheckpoint(Vector3 checkpointPos)
    {
        lastCheckpointPosition = checkpointPos;
        Debug.Log("Checkpoint gesetzt bei X = " + checkpointPos.x);
    }

    public void RespawnPlayer()
    {
        if (player == null) return;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        var movement = player.GetComponent<Walking>();

        if (movement != null)
            movement.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.position = lastCheckpointPosition;
        }
        else
        {
            player.transform.position = lastCheckpointPosition;
        }

        if (movement != null)
            movement.enabled = true;
    }





    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene("Menu");
    }
}
