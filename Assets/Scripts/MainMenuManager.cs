
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [Header("Scene")]
    public string gameSceneName = "ProvesPato";

    [Header("Cinematic Transition")]
    public CinematicSpotlight cinematicSpotlight;
    public CanvasGroup mainMenuGroup;
    public CanvasGroup titleGroup;
    public float transitionDuration = 1.5f;

    private bool isLoading = false;

    public void PlayGame()
    {
        if (isLoading) return;

        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        isLoading = true;

        mainMenuGroup.interactable = false;
        mainMenuGroup.blocksRaycasts = false;

        titleGroup.interactable = false;
        titleGroup.blocksRaycasts = false;

        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / transitionDuration
            );

            float smoothProgress = Mathf.SmoothStep(
                0f, 1f, progress
            );

            cinematicSpotlight.SetFadeAmount(smoothProgress);

            mainMenuGroup.alpha = 1f - smoothProgress;
            titleGroup.alpha = 1f - smoothProgress;

            yield return null;
        }

        cinematicSpotlight.SetFadeAmount(1f);
        mainMenuGroup.alpha = 0f;
        titleGroup.alpha = 0f;

        yield return new WaitForSecondsRealtime(0.2f);

        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Sortint del joc...");
    }
}
