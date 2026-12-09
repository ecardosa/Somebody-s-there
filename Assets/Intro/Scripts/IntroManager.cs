using UnityEngine;
using UnityEngine.Playables;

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

    [Header("Audio")]
    [SerializeField] private IntroAudioManager introAudioManager;


    private void OnEnable()
    {
        openingTimeline.stopped += OnOpeningFinished;
    }

    private void OnDisable()
    {
        openingTimeline.stopped -= OnOpeningFinished;
    }

    private void OnOpeningFinished(PlayableDirector director)
    {
        openingCanvas.SetActive(false);

        cinematicCamera.SetActive(false);

        playerCamera.enabled = true;
        playerAudioListener.enabled = true;

        carPlayerController.enabled = true;

        introAudioManager.EnterCar();

    }
}