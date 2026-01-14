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
        SceneManager.LoadScene(1);
        //SceneManager.LoadScene("Arraytest");

        //SFXManager.instance.PlayButtonSound();
    }

    public void PlayTutorial()
    {
        SceneManager.LoadScene(1);
    }

    public void PlayLevel1()
    {
        SceneManager.LoadScene(2);
    }

    public void PlayLevel2()
    {
        SceneManager.LoadScene(3);
    }

    public void PlayLevel3()
    {
        SceneManager.LoadScene(4);
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game!");    
        Application.Quit();

        //SFXManager.instance.PlayButtonSound();

    }

    public void Options()
    {
        menuCanvas.SetActive(false);
        optionsCanvas.SetActive(true);

        //SFXManager.instance.PlayButtonSound();
    }

    public void Levels()
    {
        menuCanvas.SetActive(false);
        levelCanvas.SetActive(true);

        //SFXManager.instance.PlayButtonSound();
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

        //SFXManager.instance.PlayButtonSound();
    }

}
