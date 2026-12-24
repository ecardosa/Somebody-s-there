using UnityEngine;
using System;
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

    [Header("Proximity Dialogue Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float showDistance = 6f;
    [SerializeField] private float hideDistance = 7f;

    private Story currentStory;
    private Coroutine dialogueCoroutine;

    public bool IsDialoguePlaying { get; private set; }

    // Diàleg automàtic per temps (per exemple, el de dins del cotxe).
    // Aquests diàlegs poden ser útils pels de la protagonista.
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

    // Diàleg interactiu per proximitat amb un NPC (el novio) (avança amb enter).
    public void StartProximityDialogue(
        string dialogueName,
        Transform npcTransform,
        Action onFinished = null,
        Action<string> onLineShown = null)
    {
        if (inkFile == null ||
            localizationManager == null ||
            dialogueUI == null ||
            playerTransform == null ||
            npcTransform == null)
        {
            Debug.LogError("Proximity dialogue references not assigned.");
            return;
        }

        if (IsDialoguePlaying)
        {
            EndDialogue();
        }

        currentStory = new Story(inkFile.storyJson);
        currentStory.ChoosePathString(dialogueName);

        IsDialoguePlaying = true;

        dialogueCoroutine = StartCoroutine(
            PlayProximityDialogue(npcTransform, onFinished, onLineShown)
        );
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

            string localizedText = localizationManager.GetText(dialogueID);
            string speaker = localizationManager.GetSpeaker(dialogueID);
            float duration = localizationManager.GetDuration(dialogueID);

            dialogueUI.ShowDialogue(speaker, localizedText);

            yield return new WaitForSeconds(duration);
        }

        dialogueCoroutine = null;

        EndDialogue();
    }

    private IEnumerator PlayProximityDialogue(
        Transform npcTransform,
        Action onFinished,
        Action<string> onLineShown)
    {
        bool isVisible = false;

        while (currentStory.canContinue)
        {
            string dialogueID = currentStory.Continue().Trim();

            if (string.IsNullOrEmpty(dialogueID))
            {
                continue;
            }

            string localizedText = localizationManager.GetText(dialogueID);
            string speaker = localizationManager.GetSpeaker(dialogueID);

            bool hasShownOnce = false;

            // Si ja estàvem a prop i acabem de prémer Enter, mostrem la línia nova amb màquina d'escriure.
            if (isVisible)
            {
                dialogueUI.ShowDialogue(speaker, localizedText, useTypewriter: true);
                onLineShown?.Invoke(dialogueID);
                hasShownOnce = true;
            }

            while (true)
            {
                float distance = Vector3.Distance(
                    playerTransform.position,
                    npcTransform.position
                );

                if (!isVisible && distance <= showDistance)
                {
                    // Només fa l'efecte màquina d'escriure si és el primer cop que apareix aquesta línia.
                    dialogueUI.ShowDialogue(speaker, localizedText, useTypewriter: !hasShownOnce);
                    isVisible = true;

                    if (!hasShownOnce)
                    {
                        onLineShown?.Invoke(dialogueID);
                        hasShownOnce = true;
                    }
                }
                else if (isVisible && distance > hideDistance)
                {
                    dialogueUI.HideDialogue();
                    isVisible = false;
                }

                if (isVisible &&
                    (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)))
                {
                    break;
                }

                yield return null;
            }

            yield return null;
        }

        dialogueCoroutine = null;
        EndDialogue();

        onFinished?.Invoke();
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