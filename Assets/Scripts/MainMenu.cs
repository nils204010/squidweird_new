using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    
    public void PlayGame()
    {
        SceneManager.LoadScene("Test_Level_1");
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game!");    
        Application.Quit();

    }


}
