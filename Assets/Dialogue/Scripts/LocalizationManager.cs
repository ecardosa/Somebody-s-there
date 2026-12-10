using UnityEngine;
using System;
using System.Collections.Generic;

public class LocalizationManager : MonoBehaviour
{
    [Header("Language Settings")]
    [SerializeField] private Language currentLanguage = Language.Catalan;

    [Header("Localization Files")]
    [SerializeField] private TextAsset catalanJSON;
    [SerializeField] private TextAsset spanishJSON;
    [SerializeField] private TextAsset englishJSON;

    private Dictionary<string, DialogueLine> localizedLines =
        new Dictionary<string, DialogueLine>();

    [Serializable]
    private class DialogueLine
    {
        public string id;
        public string speaker;
        public string text;
        public float duration;
    }

    [Serializable]
    private class DialogueData
    {
        public DialogueLine[] lines;
    }

    private void Awake()
    {
        LoadLanguage();
    }

    private void LoadLanguage()
    {
        TextAsset selectedJSON = null;

        switch (currentLanguage)
        {
            case Language.Catalan:
                selectedJSON = catalanJSON;
                break;

            case Language.Spanish:
                selectedJSON = spanishJSON;
                break;

            case Language.English:
                selectedJSON = englishJSON;
                break;
        }

        localizedLines.Clear();

        if (selectedJSON == null)
        {
            Debug.LogError("Localization file not assigned.");
            return;
        }

        DialogueData data =
            JsonUtility.FromJson<DialogueData>(selectedJSON.text);

        if (data == null || data.lines == null)
        {
            Debug.LogError("Invalid localization file.");
            return;
        }

        Debug.Log("Current language: " + currentLanguage);
        Debug.Log("JSON loaded: " + selectedJSON.name);

        foreach (DialogueLine line in data.lines)
        {
            localizedLines[line.id] = line;

            Debug.Log("Loaded dialogue: " + line.id + " -> " + line.text);
        }

        Debug.Log("Total dialogues loaded: " + localizedLines.Count);
    }

    public string GetText(string id)
    {
        if (localizedLines.TryGetValue(id, out DialogueLine line))
        {
            return line.text;
        }

        Debug.LogWarning("Dialogue not found: " + id);

        return id;
    }

    public string GetSpeaker(string id)
    {
        if (localizedLines.TryGetValue(id, out DialogueLine line))
        {
            return line.speaker ?? "";
        }

        return "";
    }

    public float GetDuration(string id)
    {
        if (localizedLines.TryGetValue(id, out DialogueLine line))
        {
            if (line.duration > 0)
            {
                return line.duration;
            }
        }

        return 3.0f;
    }

    public void SetLanguage(Language language)
    {
        currentLanguage = language;
        LoadLanguage();
    }
}