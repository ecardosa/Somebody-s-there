
using UnityEngine;

public class MenuNavigation : MonoBehaviour
{
    public GameObject mainMenu;
    public GameObject optionsPanel;
    public GameObject title;

    public void OpenOptions()
    {
        mainMenu.SetActive(false);
        title.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void BackToMenu()
    {
        optionsPanel.SetActive(false);
        mainMenu.SetActive(true);
        title.SetActive(true);
    }
}
