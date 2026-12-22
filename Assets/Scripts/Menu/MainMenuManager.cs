using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("Escena")]
    public string gameSceneName = "ProvesPato";

    [Header("Grups")]
    public CanvasGroup mainMenuGroup;
    public CanvasGroup titleGroup;
    public CanvasGroup optionsGroup;
    public Graphic fosNegre;
    public FlashlightMenu linterna;

    [Header("Animació")]
    public float introDelay = 0.5f;
    public float fadeDuration = 0.6f;
    public float transitionDuration = 1.5f;
    public float esperaApagada = 0.5f;

    bool isLoading;
    bool showingOptions;
    Coroutine currentTransition;

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (fosNegre == null)
        {
            GameObject go = GameObject.Find("FosNegre");
            if (go != null) fosNegre = go.GetComponent<Graphic>();
        }
        if (fosNegre != null) fosNegre.raycastTarget = false;
        PosaFos(0f);

        if (linterna == null) linterna = GetComponentInChildren<FlashlightMenu>();

        if (optionsGroup == null)
        {
            foreach (CanvasGroup g in FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (g.name == "OptionsPanel") { optionsGroup = g; break; }
        }
    }

    void Start()
    {
        Amaga(mainMenuGroup);
        Amaga(titleGroup);
        if (optionsGroup != null)
        {
            optionsGroup.gameObject.SetActive(true);
            Amaga(optionsGroup);
        }

        currentTransition = StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        yield return new WaitForSecondsRealtime(introDelay);
        yield return Fade(titleGroup, 0f, 1f);
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Fade(mainMenuGroup, 0f, 1f);

        Activa(titleGroup, true);
        Activa(mainMenuGroup, true);
        currentTransition = null;
    }

    public void PlayGame()
    {
        if (isLoading) return;
        if (currentTransition != null) StopCoroutine(currentTransition);
        currentTransition = null;
        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        isLoading = true;

        Activa(mainMenuGroup, false);
        Activa(titleGroup, false);
        Activa(optionsGroup, false);

        if (linterna != null && linterna.isActiveAndEnabled)
        {
            yield return linterna.Apaga();
            yield return new WaitForSecondsRealtime(esperaApagada);
        }

        float menuInicial = mainMenuGroup != null ? mainMenuGroup.alpha : 0f;
        float titolInicial = titleGroup != null ? titleGroup.alpha : 0f;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / transitionDuration));

            PosaFos(k);
            if (mainMenuGroup != null) mainMenuGroup.alpha = menuInicial * (1f - k);
            if (titleGroup != null) titleGroup.alpha = titolInicial * (1f - k);

            yield return null;
        }

        PosaFos(1f);
        if (mainMenuGroup != null) mainMenuGroup.alpha = 0f;
        if (titleGroup != null) titleGroup.alpha = 0f;

        yield return new WaitForSecondsRealtime(0.2f);

        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenOptions()
    {
        if (showingOptions || isLoading || optionsGroup == null) return;
        showingOptions = true;

        if (currentTransition != null) StopCoroutine(currentTransition);
        currentTransition = StartCoroutine(ShowOptions());
    }

    public void BackToMenu()
    {
        if (!showingOptions || isLoading) return;
        showingOptions = false;

        if (currentTransition != null) StopCoroutine(currentTransition);
        currentTransition = StartCoroutine(ShowMenu());
    }

    IEnumerator ShowOptions()
    {
        Activa(mainMenuGroup, false);
        Activa(titleGroup, false);

        yield return FadeBoth(mainMenuGroup, titleGroup, 0f);

        Activa(optionsGroup, true);
        yield return Fade(optionsGroup, optionsGroup.alpha, 1f);

        currentTransition = null;
    }

    IEnumerator ShowMenu()
    {
        Activa(optionsGroup, false);
        yield return Fade(optionsGroup, optionsGroup.alpha, 0f);

        yield return Fade(titleGroup, titleGroup != null ? titleGroup.alpha : 0f, 1f);
        Activa(titleGroup, true);

        yield return Fade(mainMenuGroup, mainMenuGroup != null ? mainMenuGroup.alpha : 0f, 1f);
        Activa(mainMenuGroup, true);

        currentTransition = null;
    }

    IEnumerator Fade(CanvasGroup group, float startAlpha, float endAlpha)
    {
        if (group == null) yield break;

        float elapsed = 0f;
        group.alpha = startAlpha;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeDuration));
            group.alpha = Mathf.Lerp(startAlpha, endAlpha, k);
            yield return null;
        }

        group.alpha = endAlpha;
    }

    IEnumerator FadeBoth(CanvasGroup first, CanvasGroup second, float endAlpha)
    {
        float a = first != null ? first.alpha : 0f;
        float b = second != null ? second.alpha : 0f;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeDuration));
            if (first != null) first.alpha = Mathf.Lerp(a, endAlpha, k);
            if (second != null) second.alpha = Mathf.Lerp(b, endAlpha, k);
            yield return null;
        }

        if (first != null) first.alpha = endAlpha;
        if (second != null) second.alpha = endAlpha;
    }

    void Amaga(CanvasGroup g)
    {
        if (g == null) return;
        g.alpha = 0f;
        Activa(g, false);
    }

    void Activa(CanvasGroup g, bool actiu)
    {
        if (g == null) return;
        g.interactable = actiu;
        g.blocksRaycasts = actiu;
    }

    void PosaFos(float alfa)
    {
        if (fosNegre != null)
            fosNegre.color = new Color(0f, 0f, 0f, alfa);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Sortint del joc...");
    }
}