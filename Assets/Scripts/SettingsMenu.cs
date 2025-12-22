using UnityEngine;

public class SettingsMenu : MonoBehaviour
{
    public GameObject menuRoot;

    public SpriteRenderer playerRenderer;

    private void Start()
    {
        menuRoot.SetActive(false);
        if (GameManager.Instance != null && GameManager.Instance.player != null)
            playerRenderer = GameManager.Instance.player.GetComponent<SpriteRenderer>();
    }

    public void OpenMenu()
    {
        Time.timeScale = 0f;
        menuRoot.SetActive(true);
        if (playerRenderer != null)
            foreach (var r in GameManager.Instance.player.GetComponentsInChildren<SpriteRenderer>())
                r.enabled = false;

    }

    public void CloseMenu()
    {
        Time.timeScale = 1f;
        menuRoot.SetActive(false);
        if (playerRenderer != null)
            foreach (var r in GameManager.Instance.player.GetComponentsInChildren<SpriteRenderer>())
                r.enabled = true;

    }

    public void Restart()
    {
        Time.timeScale = 1f;
        if (playerRenderer != null)
            foreach (var r in GameManager.Instance.player.GetComponentsInChildren<SpriteRenderer>())
                r.enabled = true;

        GameManager.Instance.RestartLevel();
    }

    public void Menu()
    {
        Time.timeScale = 1f;
        if (playerRenderer != null)
            foreach (var r in GameManager.Instance.player.GetComponentsInChildren<SpriteRenderer>())
                r.enabled = true;

        GameManager.Instance.GoToMenu();
    }
}
