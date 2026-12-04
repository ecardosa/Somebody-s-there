using UnityEngine;

public class IntroAudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource ambient;
    [SerializeField] private AudioSource carRadio;
    [SerializeField] private AudioSource carEngine;
    [SerializeField] private AudioSource carDoor;
    [Header("Engine Settings")]
    [SerializeField] private float engineStartTime = 11.77669f;
    [Header("Radio Settings")]
    [SerializeField] private float radioStartTime = 140f;
    [SerializeField] private float radioStopDelay = 1f;
    [Header("Door Settings")]
    [SerializeField] private AudioClip doorOpenClip;
    [SerializeField] private AudioClip doorCloseClip;

    private void Start()
    {
        PlayAmbient();
    }

    public void PlayAmbient()
    {
        if (!ambient.isPlaying)
        {
            ambient.Play();
        }
    }

    public void StopAmbient()
    {
        ambient.Stop();
    }

    public void EnterCar()
    {
        StopAmbient();

        carRadio.time = radioStartTime;
        carRadio.Play();

        PlayCarEngine();
    }

    public void StopCarRadio()
    {
        Invoke(nameof(StopRadio), radioStopDelay);
    }

    private void StopRadio()
    {
        carRadio.Stop();
    }

    public void PlayCarEngine()
    {
        carEngine.time = engineStartTime;
        carEngine.Play();
    }

    public void PlayDoorOpen()
    {
        carDoor.PlayOneShot(doorOpenClip);
    }

    public void PlayDoorClose()
    {
        carDoor.PlayOneShot(doorCloseClip);
    }
}