using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

public class IntroManager : MonoBehaviour
{
    [Header("Timeline")]
    [SerializeField] private PlayableDirector openingTimeline;

    [Header("Cameras")]
    [SerializeField] private GameObject cinematicCamera;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener playerAudioListener;

    [Header("Player")]
    [SerializeField] private CarPlayerController carPlayerController;

    [Header("UI")]
    [SerializeField] private GameObject openingCanvas;

    [Header("Fade In")]
    [Tooltip("Imatge negra opcional a pantalla completa. Si es deixa buit, es crea automàticament.")]
    [SerializeField] private Image fadeImage;
    [Tooltip("Temps que es manté totalment en negre abans de començar a aclarir-se.")]
    [SerializeField] private float initialBlackDelay = 0.25f;
    [Tooltip("Durada del fade in en segons.")]
    [SerializeField] private float fadeInDuration = 1.5f;

    [Header("Audio")]
    [SerializeField] private IntroAudioManager introAudioManager;

    private GameObject autoCreatedFadeCanvas;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        PrepareFadeOverlay();
    }

    private void Start()
    {
        fadeRoutine = StartCoroutine(FadeInFromBlack());
    }

    private void OnEnable()
    {
        if (openingTimeline != null)
        {
            openingTimeline.stopped += OnOpeningFinished;
        }
    }

    private void OnDisable()
    {
        if (openingTimeline != null)
        {
            openingTimeline.stopped -= OnOpeningFinished;
        }
    }

    private void PrepareFadeOverlay()
    {
        if (fadeImage == null)
        {
            autoCreatedFadeCanvas = new GameObject("TempIntroFadeCanvas");
            Canvas canvas = autoCreatedFadeCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            GameObject imgObj = new GameObject("FadeBlackImage");
            imgObj.transform.SetParent(autoCreatedFadeCanvas.transform, false);

            fadeImage = imgObj.AddComponent<Image>();
            fadeImage.color = Color.black;
            fadeImage.raycastTarget = false;

            RectTransform rect = fadeImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            fadeImage.gameObject.SetActive(true);
            fadeImage.raycastTarget = false;
            SetFadeAlpha(1f);
        }
    }

    private IEnumerator FadeInFromBlack()
    {
        SetFadeAlpha(1f);

        if (initialBlackDelay > 0f)
        {
            yield return new WaitForSeconds(initialBlackDelay);
        }

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeInDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float alpha = Mathf.SmoothStep(1f, 0f, t);
            SetFadeAlpha(alpha);
            yield return null;
        }

        CleanupFadeOverlay();
    }

    private void SetFadeAlpha(float alpha)
    {
        if (fadeImage == null) return;

        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }

    private void CleanupFadeOverlay()
    {
        if (autoCreatedFadeCanvas != null)
        {
            Destroy(autoCreatedFadeCanvas);
            autoCreatedFadeCanvas = null;
            fadeImage = null;
        }
        else if (fadeImage != null)
        {
            SetFadeAlpha(0f);
            fadeImage.gameObject.SetActive(false);
        }

        fadeRoutine = null;
    }

    private void OnOpeningFinished(PlayableDirector director)
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            CleanupFadeOverlay();
        }

        openingCanvas.SetActive(false);

        cinematicCamera.SetActive(false);

        playerCamera.enabled = true;
        playerAudioListener.enabled = true;

        carPlayerController.enabled = true;

        introAudioManager.EnterCar();
    }
}