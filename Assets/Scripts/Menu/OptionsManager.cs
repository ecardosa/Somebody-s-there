using UnityEngine;
using UnityEngine.Audio;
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
    public AudioMixer audioMixer;

    private int[] widths = { 1920, 1600, 1280 };
    private int[] heights = { 1080, 900, 720 };
    private bool mixerAvisat = false;

    void Start()
    {
        if (resolutionDropdown == null) resolutionDropdown = BuscaDropdown("ResolutionDropdown");
        if (displayDropdown == null) displayDropdown = BuscaDropdown("DisplayDropdown");
        if (musicSlider == null) musicSlider = BuscaSlider("SliderMusic");
        if (effectsSlider == null) effectsSlider = BuscaSlider("SliderEffects");

        if (resolutionDropdown != null)
        {
            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(new List<string>
            {
                "1920 x 1080",
                "1600 x 900",
                "1280 x 720"
            });
        }
        else Debug.LogWarning("[OptionsManager] falta ResolutionDropdown");

        if (displayDropdown != null)
        {
            displayDropdown.ClearOptions();
            displayDropdown.AddOptions(new List<string>
            {
                "Pantalla completa",
                "Finestra"
            });
        }
        else Debug.LogWarning("[OptionsManager] falta DisplayDropdown");

        int savedResolution = PlayerPrefs.GetInt("Resolution", 0);
        int savedDisplay = PlayerPrefs.GetInt("DisplayMode", 0);

        savedResolution = Mathf.Clamp(savedResolution, 0, widths.Length - 1);
        savedDisplay = Mathf.Clamp(savedDisplay, 0, 1);

        if (resolutionDropdown != null)
            resolutionDropdown.SetValueWithoutNotify(savedResolution);
        if (displayDropdown != null)
            displayDropdown.SetValueWithoutNotify(savedDisplay);

        ApplyResolution(savedResolution);

        float savedMusic = PlayerPrefs.GetFloat("MusicVolume", 1f);
        float savedEffects = PlayerPrefs.GetFloat("EffectsVolume", 1f);

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(savedMusic);
        else Debug.LogWarning("[OptionsManager] falta SliderMusic");

        if (effectsSlider != null)
            effectsSlider.SetValueWithoutNotify(savedEffects);
        else Debug.LogWarning("[OptionsManager] falta SliderEffects");

        ApplyMusicVolume(savedMusic);
        ApplyEffectsVolume(savedEffects);

        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.AddListener(ChangeResolution);
        if (displayDropdown != null)
            displayDropdown.onValueChanged.AddListener(ChangeDisplayMode);
        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(ChangeMusicVolume);
        if (effectsSlider != null)
            effectsSlider.onValueChanged.AddListener(ChangeEffectsVolume);
    }

    TMP_Dropdown BuscaDropdown(string nom)
    {
        GameObject go = GameObject.Find(nom);
        return go != null ? go.GetComponent<TMP_Dropdown>() : null;
    }

    Slider BuscaSlider(string nom)
    {
        GameObject go = GameObject.Find(nom);
        return go != null ? go.GetComponent<Slider>() : null;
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
        FullScreenMode mode = PlayerPrefs.GetInt("DisplayMode", 0) == 0
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;

        Screen.SetResolution(widths[index], heights[index], mode);
        Debug.Log("[OptionsManager] pantalla: " + widths[index] + "x" + heights[index] + " " + mode);
    }

    public void ChangeDisplayMode(int index)
    {
        PlayerPrefs.SetInt("DisplayMode", index);
        PlayerPrefs.Save();

        ApplyDisplayMode(index);
    }

    void ApplyDisplayMode(int index)
    {
        int res = Mathf.Clamp(PlayerPrefs.GetInt("Resolution", 0), 0, widths.Length - 1);
        ApplyResolution(res);
    }

    public void ChangeMusicVolume(float value)
    {
        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();

        ApplyMusicVolume(value);
    }

    public void ChangeEffectsVolume(float value)
    {
        PlayerPrefs.SetFloat("EffectsVolume", value);
        PlayerPrefs.Save();

        ApplyEffectsVolume(value);
    }

    void ApplyMusicVolume(float value)
    {
        value = Mathf.Clamp01(value);

        if (audioMixer != null)
            AplicaAlMixer("MusicVolume", value);
    }

    void ApplyEffectsVolume(float value)
    {
        value = Mathf.Clamp01(value);

        if (audioMixer != null)
            AplicaAlMixer("EffectsVolume", value);
    }

    void AplicaAlMixer(string parametre, float value)
    {
        float db = value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;

        if (!audioMixer.SetFloat(parametre, db) && !mixerAvisat)
        {
            mixerAvisat = true;
            Debug.LogWarning("[OptionsManager] el mixer no té el paràmetre " + parametre);
        }
    }
}