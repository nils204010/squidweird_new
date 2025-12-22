using UnityEngine;

public class SettingsButtonWorld : MonoBehaviour
{
    public SettingsMenu settingsMenu;

    private void OnMouseDown()
    {
        settingsMenu.OpenMenu();
    }
}
