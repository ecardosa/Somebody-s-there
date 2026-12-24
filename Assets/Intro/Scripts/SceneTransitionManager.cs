using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private CanvasGroup blackBackground;
    [SerializeField] private CanvasGroup gameTitle;

    [Header("Audio")]
    [SerializeField] private AudioSource doorAudioSource;
    [SerializeField] private AudioClip doorSound;

    [Header("Ambient Audio")]
    [SerializeField] private IntroAudioManager introAudioManager;
    [SerializeField] private float ambientFadeOutDuration = 2f;

    [Header("Transition Times")]
    [SerializeField] private float fadeOutDuration = 1f;
    [SerializeField] private float titleDelay = 0.5f;
    [SerializeField] private float titleHold = 3f;
    [SerializeField] private float titleFadeOut = 1f;
    [SerializeField] private float fadeInDuration = 1.5f;

    public static SceneTransitionManager Instance { get; private set; }

    public bool IsTransitioning { get; private set; }

    // Estat persistent de la llanterna.
    private bool hasSavedFlashlightState = false;
    private bool savedHasFlashlight;
    private bool savedLightOn;
    private float savedBatteryPercentage;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        blackBackground.alpha = 0f;
        gameTitle.alpha = 0f;
    }

    // MÈTODE PER GUARDAR ESTAT DE LA LLANTERNA //
    public void SaveFlashlightState(HorrorPlayerController player)
    {
        if (player == null || player.flashlight == null)
        {
            hasSavedFlashlightState = false;
            return;
        }

        savedHasFlashlight = player.hasFlashlight;
        savedLightOn = player.flashlight.IsLightOn;
        savedBatteryPercentage = player.flashlight.BatteryPercentage;

        hasSavedFlashlightState = true;
    }

    // MÈTODE PER RESTAURAR ESTAT DE LA LLANTERNA //
    private void RestoreFlashlightState(HorrorPlayerController player)
    {
        if (!hasSavedFlashlightState)
            return;

        if (player == null || player.flashlight == null)
        {
            return;
        }

        player.hasFlashlight = savedHasFlashlight;

        player.flashlight.RestoreState(
            savedLightOn,
            savedBatteryPercentage
        );

        hasSavedFlashlightState = false;
    }

    // Carrega l'escena sense títol (apareixerà com a LoadScene (string) a l'Inspector)
    public void LoadScene(string sceneName)
    {
        LoadScene(sceneName, false);
    }

    // Opcional: si des de l'Inspector també vols poder carregar-la amb títol
    public void LoadSceneWithTitle(string sceneName)
    {
        LoadScene(sceneName, true);
    }

    public void LoadScene(string sceneName, bool showTitle)
    {
        if (IsTransitioning)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Escena no disponible: " + sceneName);
            return;
        }

        StartCoroutine(TransitionRoutine(sceneName, showTitle));
    }

    private IEnumerator TransitionRoutine(
        string sceneName, bool showTitle)
    {
        IsTransitioning = true;

        // So de la porta.
        if (doorSound != null && doorAudioSource != null)
            doorAudioSource.PlayOneShot(doorSound);

        // Fade out de l'ambient nocturn.
        if (introAudioManager != null)
        {
            StartCoroutine(
                introAudioManager.FadeOutNightAmbient(
                    ambientFadeOutDuration
                )
            );
        }

        // Fos a negre.
        yield return FadeGroup(
            blackBackground, 1f, fadeOutDuration);

        // Carreguem l'escena en segon pla.
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        operation.allowSceneActivation = false;

        // Presentació del títol.
        if (showTitle)
        {
            yield return new WaitForSecondsRealtime(titleDelay);

            gameTitle.alpha = 1f;

            yield return new WaitForSecondsRealtime(titleHold);

            yield return FadeGroup(gameTitle, 0f, titleFadeOut);
        }

        // Esperem que l'escena estigui preparada.
        while (operation.progress < 0.9f)
            yield return null;

        operation.allowSceneActivation = true;

        while (!operation.isDone)
            yield return null;

        yield return null;

        // Busquem el Player de la nova escena.
        HorrorPlayerController newPlayer =
            FindFirstObjectByType<HorrorPlayerController>();

        // Restaurem l'estat de la llanterna.
        RestoreFlashlightState(newPlayer);

        // Recuperem la imatge.
        yield return FadeGroup(
            blackBackground, 0f, fadeInDuration);

        IsTransitioning = false;
    }

    private IEnumerator FadeGroup(
        CanvasGroup group, float target, float duration)
    {
        float initial = group.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            group.alpha = Mathf.Lerp(
                initial, target, elapsed / duration);

            yield return null;
        }

        group.alpha = target;
    }
}