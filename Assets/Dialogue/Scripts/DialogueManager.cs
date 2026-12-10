using UnityEngine;
using System.Collections;
using Ink.Runtime;
using Ink.UnityIntegration;

public class DialogueManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LocalizationManager localizationManager;
    [SerializeField] private DialogueUI dialogueUI;

    [Header("Ink Story")]
    [SerializeField] private InkFile inkFile;

    private Story currentStory;
    private Coroutine dialogueCoroutine;

    public bool IsDialoguePlaying { get; private set; }

    public void StartDialogue(string dialogueName)
    {
        if (inkFile == null ||
            localizationManager == null ||
            dialogueUI == null)
        {
            Debug.LogError("Dialogue references not assigned.");
            return;
        }

        if (IsDialoguePlaying)
        {
            Debug.LogWarning("A dialogue is already playing.");
            return;
        }

        currentStory = new Story(inkFile.storyJson);
        currentStory.ChoosePathString(dialogueName);

        IsDialoguePlaying = true;

        dialogueCoroutine = StartCoroutine(PlayDialogue());
    }

    private IEnumerator PlayDialogue()
    {
        while (currentStory.canContinue)
        {
            string dialogueID = currentStory.Continue().Trim();

            if (string.IsNullOrEmpty(dialogueID))
            {
                continue;
            }

            string localizedText =
                localizationManager.GetText(dialogueID);

            string speaker =
                localizationManager.GetSpeaker(dialogueID);

            float duration =
                localizationManager.GetDuration(dialogueID);

            dialogueUI.ShowDialogue(speaker, localizedText);

            yield return new WaitForSeconds(duration);
        }

        dialogueCoroutine = null;

        EndDialogue();
    }

    public void EndDialogue()
    {
        if (dialogueCoroutine != null)
        {
            StopCoroutine(dialogueCoroutine);
            dialogueCoroutine = null;
        }

        IsDialoguePlaying = false;
        currentStory = null;

        dialogueUI.HideDialogue();

        Debug.Log("Dialogue finished.");
    }

    // Temporary testing methods.

    [ContextMenu("Test Start Dialogue")]
    private void TestStartDialogue()
    {
        StartDialogue("test_dialogue");
    }

    [ContextMenu("Test End Dialogue")]
    private void TestEndDialogue()
    {
        EndDialogue();
    }
}