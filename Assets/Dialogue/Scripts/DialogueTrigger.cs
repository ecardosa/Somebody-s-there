using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Dialogue Settings")]
    [SerializeField] private string dialogueName;
    [SerializeField] private bool playOnlyOnce = true;

    private bool hasPlayed = false;

    public void TriggerDialogue()
    {
        if (playOnlyOnce && hasPlayed)
        {
            return;
        }

        if (dialogueManager == null)
        {
            Debug.LogError("DialogueManager not assigned.");
            return;
        }

        if (dialogueManager.IsDialoguePlaying)
        {
            return;
        }

        dialogueManager.StartDialogue(dialogueName);

        hasPlayed = dialogueManager.IsDialoguePlaying;
    }

    [ContextMenu("Test Trigger Dialogue")]
    private void TestTriggerDialogue()
    {
        TriggerDialogue();
    }
}