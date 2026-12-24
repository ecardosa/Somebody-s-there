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

    [Header("Design Settings")]
    [SerializeField] private bool showSpeaker = true;
    [SerializeField] private bool showSeparator = false;

    [Header("Fade Settings")]
    [SerializeField] private float fadeInDuration = 0.35f;
    [SerializeField] private float fadeOutDuration = 0.45f;

    [Header("Typewriter Settings")]
    [SerializeField] private bool enableTypewriter = true;
    [SerializeField] private float charactersPerSecond = 45f;

    [Header("Speaker Colors")]
    [Tooltip("Noms del JSON (sense importar majúscules) que sortiran en blau.")]
    [SerializeField] private string[] noviaSpeakerNames = { "Novia" };
    [SerializeField] private Color noviaSpeakerColor = new Color(0.35f, 0.65f, 1f, 1f);

    private Color defaultSpeakerColor;

    private Coroutine fadeCoroutine;
    private Coroutine typewriterCoroutine;

    private void Awake()
    {
        if (speakerText != null)
        {
            defaultSpeakerColor = speakerText.color;
        }
        canvasGroup.alpha = 0f;
        dialoguePanel.SetActive(false);
    }

    public void ShowDialogue(string speaker, string text, bool useTypewriter = true)
    {
        bool hasSpeaker = !string.IsNullOrWhiteSpace(speaker);

        if (speakerText != null)
        {
            speakerText.text = (showSpeaker && hasSpeaker)
                ? speaker.ToUpperInvariant()
                : "";

            if (showSpeaker && hasSpeaker)
            {
                speakerText.color = IsNoviaSpeaker(speaker)
                    ? noviaSpeakerColor
                    : defaultSpeakerColor;
            }

            speakerText.gameObject.SetActive(showSpeaker && hasSpeaker);
        }

        if (separator != null)
        {
            separator.SetActive(showSeparator && hasSpeaker);
        }

        StopTypewriter();

        dialogueText.text = text;
        dialogueText.gameObject.SetActive(true);
        dialoguePanel.SetActive(true);

        if (enableTypewriter && useTypewriter)
        {
            typewriterCoroutine = StartCoroutine(TypewriterRoutine());
        }
        else
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        StartFade(1f, fadeInDuration);
    }

    public void HideDialogue()
    {
        if (!dialoguePanel.activeSelf)
            return;

        StopTypewriter();
        StartFade(0f, fadeOutDuration);
    }

    private void StopTypewriter()
    {
        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }
    }

    private IEnumerator TypewriterRoutine()
    {
        dialogueText.ForceMeshUpdate();
        int totalCharacters = dialogueText.textInfo.characterCount;
        dialogueText.maxVisibleCharacters = 0;

        float delay = 1f / Mathf.Max(1f, charactersPerSecond);
        float timer = 0f;
        int visibleCount = 0;

        while (visibleCount < totalCharacters)
        {
            timer += Time.deltaTime;

            while (timer >= delay && visibleCount < totalCharacters)
            {
                timer -= delay;
                visibleCount++;
                dialogueText.maxVisibleCharacters = visibleCount;
            }

            yield return null;
        }

        dialogueText.maxVisibleCharacters = int.MaxValue;
        typewriterCoroutine = null;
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

            if (speakerText != null) speakerText.text = "";
            dialogueText.text = "";
        }

        fadeCoroutine = null;
    }

    private bool IsNoviaSpeaker(string speaker)
    {
        if (noviaSpeakerNames == null || string.IsNullOrWhiteSpace(speaker))
            return false;

        string trimmedSpeaker = speaker.Trim();

        foreach (string name in noviaSpeakerNames)
        {
            if (!string.IsNullOrWhiteSpace(name) &&
                string.Equals(trimmedSpeaker, name.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}