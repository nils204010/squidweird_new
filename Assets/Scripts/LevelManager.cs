using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{

    public GameObject scriptHolder;
    public Camera cam;
    public GameObject player;

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    }

    public void Menu()
    {
        SceneManager.LoadScene("Menu");
    }

    public void NextLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("Player entered!");
            ShowCanvas();        
            
        }

    }

    public void ShowCanvas()
    {
        Vector3 screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);

        Vector3 worldPos = cam.ScreenToWorldPoint(screenCenter);
        worldPos.z = 0f; 

        scriptHolder.transform.position = worldPos;
        scriptHolder.SetActive(true);

        var script = player.GetComponent<BeardVisualizer2D_GrapplePhysics>();
        script.enabled = false;

    }


}
