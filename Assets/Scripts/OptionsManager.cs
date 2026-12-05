
using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class OptionsManager : MonoBehaviour
{
    [Header("Pantalla")]
    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown displayDropdown;

    private int[] widths = { 1920, 1600, 1280 };
    private int[] heights = { 1080, 900, 720 };

    void Start()
    {
        // Opcions de resolució
        resolutionDropdown.ClearOptions();

        resolutionDropdown.AddOptions(new List<string>
        {
            "1920 x 1080",
            "1600 x 900",
            "1280 x 720"
        });

        // Opcions de pantalla
        displayDropdown.ClearOptions();

        displayDropdown.AddOptions(new List<string>
        {
            "Pantalla completa",
            "Finestra"
        });

        // Connectar els esdeveniments
        resolutionDropdown.onValueChanged.AddListener(ChangeResolution);
        displayDropdown.onValueChanged.AddListener(ChangeDisplayMode);

        resolutionDropdown.SetValueWithoutNotify(0);
        displayDropdown.SetValueWithoutNotify(0);
    }

    public void ChangeResolution(int index)
    {
        if (index < 0 || index >= widths.Length)
            return;

        Screen.SetResolution(
            widths[index],
            heights[index],
            Screen.fullScreenMode
        );
    }

    public void ChangeDisplayMode(int index)
    {
        if (index == 0)
        {
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        }
        else
        {
            Screen.fullScreenMode = FullScreenMode.Windowed;
        }
    }
}
