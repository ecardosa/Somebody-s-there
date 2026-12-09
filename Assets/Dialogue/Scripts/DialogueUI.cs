using UnityEngine;
using TMPro;

public class DialogueUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI dialogueText;

    private void Awake()
    {
        HideDialogue();
    }

    public void ShowDialogue(string text)
    {
        dialogueText.text = text;
        dialogueText.gameObject.SetActive(true);
    }

    public void HideDialogue()
    {
        dialogueText.text = "";
        dialogueText.gameObject.SetActive(false);
    }
}