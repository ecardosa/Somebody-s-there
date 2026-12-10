using UnityEngine;
using TMPro;
using System.Collections;

public class DialogueUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI speakerText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private GameObject separator;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Fade Settings")]
    [SerializeField] private float fadeInDuration = 0.35f;
    [SerializeField] private float fadeOutDuration = 0.45f;

    private Coroutine fadeCoroutine;

    private void Awake()
    {
        canvasGroup.alpha = 0f;
        dialoguePanel.SetActive(false);
    }

    public void ShowDialogue(string speaker, string text)
    {
        bool hasSpeaker = !string.IsNullOrWhiteSpace(speaker);

        speakerText.text = hasSpeaker
            ? speaker.ToUpperInvariant()
            : "";

        speakerText.gameObject.SetActive(hasSpeaker);
        separator.SetActive(hasSpeaker);

        RectTransform textRect = dialogueText.rectTransform;

        Vector2 offsetMax = textRect.offsetMax;

        offsetMax.y = hasSpeaker ? -70f : -25f;

        textRect.offsetMax = offsetMax;

        dialogueText.text = text;
        dialogueText.gameObject.SetActive(true);

        dialoguePanel.SetActive(true);

        StartFade(1f, fadeInDuration);
    }

    public void HideDialogue()
    {
        if (!dialoguePanel.activeSelf)
            return;

        StartFade(0f, fadeOutDuration);
    }

    private void StartFade(float targetAlpha, float duration)
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        fadeCoroutine = StartCoroutine(
            Fade(targetAlpha, duration)
        );
    }

    private IEnumerator Fade(float targetAlpha, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);

            progress = Mathf.SmoothStep(0f, 1f, progress);

            canvasGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                progress
            );

            yield return null;
        }

        canvasGroup.alpha = targetAlpha;

        if (targetAlpha == 0f)
        {
            dialoguePanel.SetActive(false);

            speakerText.text = "";
            dialogueText.text = "";
        }

        fadeCoroutine = null;
    }
}