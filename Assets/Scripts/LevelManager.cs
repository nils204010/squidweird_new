using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class LevelManager : MonoBehaviour
{
    public GameObject scriptHolder;           // Canvas oder UI-Element
    public Camera cam;
    public GameObject player;
    [SerializeField] private Transform transportBox;
    [SerializeField] private Transform boxRespawn;
    [SerializeField] private Transform playerPf;

    public BeardManager beardManager;

    public GameObject respawnPrefab;

    public GameObject menuCanvas;
    public GameObject controlCanvas;
    public GameObject volumeCanvas;

    public GameObject gameOverCanvas;
    public GameObject gameOverCanvasSeagull;
    public GameObject LevelFinishedCanvas;

    [Header("Respawn Points (Element 0 = Start Point)")]
    [SerializeField] private RespawnPoint[] respawnPoints;

    private RespawnPoint activeRespawnPoint;


    public void Restart()
    {
        Time.timeScale = 1f;                  // Zeit zurücksetzen
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        SFXManager.instance.PlayButtonSound();
    }

    public void Menu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
        SFXManager.instance.PlayButtonSound();

    }

    public void NextLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        SFXManager.instance.PlayButtonSound();

    }

    public void GameOver()
    {
        SFXManager.instance.PlayDeathSound(player.transform, 1f);
        beardManager.ResetAll();
        
        
        // Spiel einfrieren
        Time.timeScale = 0f;
        
        // Canvas positionieren
        //Vector3 screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        //Vector3 worldPos = cam.ScreenToWorldPoint(screenCenter);
        //worldPos.z = 0f;
        //gameOverCanvas.transform.position = worldPos;
        gameOverCanvas.SetActive(true);

        SFXManager.instance.PlayGameOverSound(player.transform, 1f);
    }

    public void LevelFinished()
    {
        SFXManager.instance.PlayLevelFinishedSound(player.transform, 1f);
        
        // Spiel einfrieren
        Time.timeScale = 0f;

        // Canvas positionieren
        Vector3 screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
        Vector3 worldPos = cam.ScreenToWorldPoint(screenCenter);
        worldPos.z = 0f;
        LevelFinishedCanvas.transform.position = worldPos;
        LevelFinishedCanvas.SetActive(true);

    }


    //BoxRespawn
    public void RespawnBox()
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

    public void ActivateRespawnPoint(RespawnPoint newRespawnPoint)
    {
        if (activeRespawnPoint == newRespawnPoint)
            return;

        if (activeRespawnPoint != null)
            activeRespawnPoint.SetActive(false);

        activeRespawnPoint = newRespawnPoint;
        activeRespawnPoint.SetActive(true);
    }

    public void RespawnPlayer()
    {
        // 1. Hide the Death Canvas immediately so the player sees the game
        gameOverCanvas.SetActive(false);
        if (gameOverCanvasSeagull != null)
            gameOverCanvasSeagull.SetActive(false);   
        StartCoroutine(RespawnCoroutine());
        
    }

    public void Respawn2()
    {
        StartCoroutine(wait());
    }

    private IEnumerator wait()
    {
        yield return new WaitForSeconds(.1f);
        StartCoroutine(RespawnCoroutine());
    }

    private IEnumerator RespawnCoroutine()
    {   
        // 3. Unpause the game
        Time.timeScale = 1f;

        // REMOVED: yield return new WaitForFixedUpdate(); 
        // causing the coroutine to hang if the physics frame had already passed.

        if (player == null || activeRespawnPoint == null) yield break;

        Vector3 spawnPos = activeRespawnPoint.transform.position;
        Debug.Log($"Respawning player to {spawnPos}");

        // --- STEP 1: Disable Control & Physics ---
        var scripts = player.GetComponentsInChildren<MonoBehaviour>();
        foreach (var s in scripts) s.enabled = false;

        FixedJoint2D[] joints = player.GetComponentsInChildren<FixedJoint2D>();
        foreach (var j in joints) j.enabled = false;

        Rigidbody2D[] rbs = player.GetComponentsInChildren<Rigidbody2D>();
        foreach (var rb in rbs)
        {
            rb.linearVelocity = Vector2.zero; // Note: In newer Unity versions 'velocity' is 'linearVelocity'
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic; // Make kinematic so they don't fight the teleport
        }

        // --- STEP 2: Teleport ---
        // We do this immediately without waiting
        yield return new WaitForFixedUpdate();

        player.transform.position = spawnPos;
        foreach (var rb in rbs)
        {
            rb.position = spawnPos;
        }

        // --- STEP 3: Wait for Physics Sync ---
        // NOW we wait. This allows the physics engine to acknowledge the 
        // new position while the body is Kinematic, preventing "glitching".
        yield return new WaitForFixedUpdate();

        // --- STEP 4: Restore Physics ---
        foreach (var rb in rbs)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
        }

        // --- STEP 5: Re-enable Logic ---
        // We can reuse your existing helper or do it here. 
        // It's often safer to wait one more frame or just enable them now.
        foreach (var j in joints) j.enabled = true;
        foreach (var s in scripts) s.enabled = true;
    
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
            
        }

        public void leaveMenuCanvas()
        {   
            Debug.Log("Close Menu");
            menuCanvas.SetActive(false);
            controlCanvas.SetActive(false);
            Time.timeScale = 1f;

            SFXManager.instance.PlayButtonSound();

        }

        public void loadControlCanvas()
        {   
            menuCanvas.SetActive(false);
            controlCanvas.SetActive(true);

            SFXManager.instance.PlayButtonSound();
        
        }

        public void leaveControlCanvas()
        {
            controlCanvas.SetActive(false);
            menuCanvas.SetActive(true);

            SFXManager.instance.PlayButtonSound();
        }

        public void loadVolumeCanvas()
        {   
            menuCanvas.SetActive(false);
            volumeCanvas.SetActive(true);         

            SFXManager.instance.PlayButtonSound();   
        }

        public void leaveVolumeCanvas()
        {
            volumeCanvas.SetActive(false);
            menuCanvas.SetActive(true);

            SFXManager.instance.PlayButtonSound();
        }
}