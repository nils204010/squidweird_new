using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;


public class MainMenu : MonoBehaviour
{

    public GameObject menuCanvas;
    public GameObject levelCanvas;
    public GameObject optionsCanvas;
    
    public void PlayGame()
    {
        SceneManager.LoadScene("Test_Level_1");
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game!");    
        Application.Quit();

    }

    public void Options()
    {
        menuCanvas.SetActive(false);
        optionsCanvas.SetActive(true);
    }

    public void Levels()
    {
        menuCanvas.SetActive(false);
        levelCanvas.SetActive(true);
    }

    public void Menu()
    {
        if(levelCanvas.activeSelf)
        {
            levelCanvas.SetActive(false);
        }
        else
        {
            optionsCanvas.SetActive(false);
        }
        menuCanvas.SetActive(true);
    }

}
