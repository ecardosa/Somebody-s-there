
using System.Collections;
using UnityEngine;

public class MenuNavigation : MonoBehaviour
{
    [Header("Canvas Groups")]
    public CanvasGroup mainMenuGroup;
    public CanvasGroup titleGroup;
    public CanvasGroup optionsGroup;

    [Header("Animation")]
    public float fadeDuration = 0.6f;
    public float introDelay = 0.5f;

    private Coroutine currentTransition;
    private bool showingOptions = false;

    void Start()
    {
        mainMenuGroup.alpha = 0f;
        mainMenuGroup.interactable = false;
        mainMenuGroup.blocksRaycasts = false;

        titleGroup.alpha = 0f;
        titleGroup.interactable = false;
        titleGroup.blocksRaycasts = false;

        optionsGroup.gameObject.SetActive(true);
        optionsGroup.alpha = 0f;
        optionsGroup.interactable = false;
        optionsGroup.blocksRaycasts = false;

        StartCoroutine(InitialMenuAnimation());
    }

    IEnumerator InitialMenuAnimation()
    {
        yield return new WaitForSecondsRealtime(introDelay);

        yield return StartCoroutine(Fade(titleGroup, 0f, 1f));

        yield return new WaitForSecondsRealtime(0.35f);

        yield return StartCoroutine(Fade(mainMenuGroup, 0f, 1f));

        titleGroup.interactable = true;
        titleGroup.blocksRaycasts = true;

        mainMenuGroup.interactable = true;
        mainMenuGroup.blocksRaycasts = true;
    }

    public void OpenOptions()
    {
        if (showingOptions) return;
        showingOptions = true;

        if (currentTransition != null)
            StopCoroutine(currentTransition);

        currentTransition = StartCoroutine(ShowOptions());
    }

    public void BackToMenu()
    {
        if (!showingOptions) return;
        showingOptions = false;

        if (currentTransition != null)
            StopCoroutine(currentTransition);

        currentTransition = StartCoroutine(ShowMenu());
    }

    IEnumerator ShowOptions()
    {
        mainMenuGroup.interactable = false;
        mainMenuGroup.blocksRaycasts = false;
        titleGroup.interactable = false;
        titleGroup.blocksRaycasts = false;

        yield return StartCoroutine(FadeBoth(
            mainMenuGroup, titleGroup, 1f, 0f
        ));

        optionsGroup.interactable = true;
        optionsGroup.blocksRaycasts = true;

        yield return StartCoroutine(Fade(optionsGroup, 0f, 1f));

        currentTransition = null;
    }

    IEnumerator ShowMenu()
    {
        optionsGroup.interactable = false;
        optionsGroup.blocksRaycasts = false;

        yield return StartCoroutine(Fade(optionsGroup, 1f, 0f));

        titleGroup.interactable = true;
        titleGroup.blocksRaycasts = true;

        yield return StartCoroutine(Fade(titleGroup, 0f, 1f));

        mainMenuGroup.interactable = true;
        mainMenuGroup.blocksRaycasts = true;

        yield return StartCoroutine(Fade(mainMenuGroup, 0f, 1f));

        currentTransition = null;
    }

    IEnumerator Fade(CanvasGroup group, float startAlpha, float endAlpha)
    {
        float elapsed = 0f;
        group.alpha = startAlpha;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            group.alpha = Mathf.Lerp(startAlpha, endAlpha, smoothT);

            yield return null;
        }

        group.alpha = endAlpha;
    }

    IEnumerator FadeBoth(
        CanvasGroup first,
        CanvasGroup second,
        float startAlpha,
        float endAlpha)
    {
        float elapsed = 0f;

        first.alpha = startAlpha;
        second.alpha = startAlpha;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / fadeDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float alpha = Mathf.Lerp(startAlpha, endAlpha, smoothT);

            first.alpha = alpha;
            second.alpha = alpha;

            yield return null;
        }

        first.alpha = endAlpha;
        second.alpha = endAlpha;
    }
}
