using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.EventSystems;

public class LevelManager : MonoBehaviour
{
    public GameObject scriptHolder;           // Canvas oder UI-Element
    public Camera cam;
    public GameObject player;
    [SerializeField] private Transform transportBox;
    [SerializeField] private Transform boxRespawn;
    public GameObject respawnPrefab;

    public GameObject menuCanvas;
    public GameObject menuButton;
    public GameObject controlCanvas;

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
        menuButton.SetActive(true); 
    }

    public void NextLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        menuButton.SetActive(true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggered && other.CompareTag("Player"))
        {
            triggered = true;
            Debug.Log("Player entered!");
            ShowCanvas();
            menuButton.SetActive(false);        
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

        // // Canvas positionieren
        // Vector3 screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        // Vector3 worldPos = cam.ScreenToWorldPoint(screenCenter);
        // worldPos.z = 0f;
        // scriptHolder.transform.position = worldPos;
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




    //Menu Canvas
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (!menuCanvas.activeSelf)
                    {
                        //if (Input.GetKeyDown(KeyCode.Escape))
                            loadMenuCanvas();
                    }
                    else
                    {
                        //if (Input.GetKeyDown(KeyCode.Escape))
                            leaveMenuCanvas();
                    }
                }
        }

        public void loadMenuCanvas()
        { 
            Debug.Log("Open Menu");
            Time.timeScale  = 0f;
            menuCanvas.SetActive(true);
            // menuButton.SetActive(false);
            
        }

        public void leaveMenuCanvas()
        {   
            Debug.Log("Close Menu");
            menuCanvas.SetActive(false);
            controlCanvas.SetActive(false);
            Time.timeScale = 1f;
            // menuButton.SetActive(true);
        }

        public void loadControlCanvas()
        {   
            menuCanvas.SetActive(false);
            controlCanvas.SetActive(true);
        }

        public void leaveControlCanvas()
        {
            controlCanvas.SetActive(false);
            menuCanvas.SetActive(true);
        }
}