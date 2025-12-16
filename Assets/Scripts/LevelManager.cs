using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LevelManager : MonoBehaviour
{
    public GameObject scriptHolder;           // Canvas oder UI-Element
    public Camera cam;
    public GameObject player;
    [SerializeField] private Transform transportBox;
    [SerializeField] private Transform boxRespawn;
    public GameObject respawnPrefab;

    private bool triggered = false;           // verhindert mehrfaches Auslösen

    public void Restart()
    {
        Time.timeScale = 1f;                  // Zeit zurücksetzen
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Menu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    public void NextLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggered && other.CompareTag("Player"))
        {
            triggered = true;
            Debug.Log("Player entered!");
            ShowCanvas();        
        }

        if (!triggered && other.CompareTag("TransportBox"))
        {
            Debug.Log("Box entered!");
            RespawnBox();        
        }
    }

    public void ShowCanvas()
    {
        // Spiel einfrieren
        Time.timeScale = 0f;

        // Canvas positionieren
        Vector3 screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        Vector3 worldPos = cam.ScreenToWorldPoint(screenCenter);
        worldPos.z = 0f;
        scriptHolder.transform.position = worldPos;
        scriptHolder.SetActive(true);

        // Spieler-Script deaktivieren
        var script = player.GetComponent<BeardVisualizer2D_GrapplePhysics>();
        if (script != null) script.enabled = false;
    }



    private void RespawnBox()
    {
        StartCoroutine(RespawnBoxRoutine());
    }

    IEnumerator RespawnBoxRoutine()
    {
        if (transportBox == null || boxRespawn == null) yield break;
        Rigidbody2D rb = transportBox.GetComponent<Rigidbody2D>();

        respawnPrefab.SetActive(true);

        yield return new WaitForSeconds(0.5f);
        
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = 0f;
        rb.Sleep();
        transportBox.transform.rotation = Quaternion.identity;
        transportBox.position = boxRespawn.position;

        yield return new WaitForSeconds(0.5f);

        respawnPrefab.SetActive(false);
    }
}