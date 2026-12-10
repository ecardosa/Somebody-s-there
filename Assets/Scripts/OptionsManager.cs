
using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class OptionsManager : MonoBehaviour
{
    [Header("Pantalla")]
    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown displayDropdown;

    [Header("Audio")]
    public Slider musicSlider;
    public Slider effectsSlider;

    private int[] widths = { 1920, 1600, 1280 };
    private int[] heights = { 1080, 900, 720 };

    void Start()
    {
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(new List<string>
        {
            "1920 x 1080",
            "1600 x 900",
            "1280 x 720"
        });

        displayDropdown.ClearOptions();
        displayDropdown.AddOptions(new List<string>
        {
            "Pantalla completa",
            "Finestra"
        });

        int savedResolution = PlayerPrefs.GetInt("Resolution", 0);
        int savedDisplay = PlayerPrefs.GetInt("DisplayMode", 0);

        savedResolution = Mathf.Clamp(savedResolution, 0, widths.Length - 1);
        savedDisplay = Mathf.Clamp(savedDisplay, 0, 1);

        resolutionDropdown.SetValueWithoutNotify(savedResolution);
        displayDropdown.SetValueWithoutNotify(savedDisplay);

        ApplyResolution(savedResolution);
        ApplyDisplayMode(savedDisplay);

        float savedMusic = PlayerPrefs.GetFloat("MusicVolume", 1f);
        float savedEffects = PlayerPrefs.GetFloat("EffectsVolume", 1f);

        musicSlider.SetValueWithoutNotify(savedMusic);
        effectsSlider.SetValueWithoutNotify(savedEffects);

        resolutionDropdown.onValueChanged.AddListener(ChangeResolution);
        displayDropdown.onValueChanged.AddListener(ChangeDisplayMode);

        musicSlider.onValueChanged.AddListener(ChangeMusicVolume);
        effectsSlider.onValueChanged.AddListener(ChangeEffectsVolume);
    }

    public void ChangeResolution(int index)
    {
        if (index < 0 || index >= widths.Length) return;

        PlayerPrefs.SetInt("Resolution", index);
        PlayerPrefs.Save();

        ApplyResolution(index);
    }

    void ApplyResolution(int index)
    {
        Screen.SetResolution(
            widths[index],
            heights[index],
            Screen.fullScreenMode
        );
    }

    public void ChangeDisplayMode(int index)
    {
        PlayerPrefs.SetInt("DisplayMode", index);
        PlayerPrefs.Save();

        ApplyDisplayMode(index);
    }

    void ApplyDisplayMode(int index)
    {
        if (index == 0)
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        else
            Screen.fullScreenMode = FullScreenMode.Windowed;
    }

    public void ChangeMusicVolume(float value)
    {
        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();
    }

    public void ChangeEffectsVolume(float value)
    {
        PlayerPrefs.SetFloat("EffectsVolume", value);
        PlayerPrefs.Save();
    }
}
