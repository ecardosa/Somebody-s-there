using UnityEngine;
using System.Collections;

public class IntroAudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource ambient;
    [SerializeField] private AudioSource carRadio;
    [SerializeField] private AudioSource carEngine;
    [SerializeField] private AudioSource carDoor;
    [SerializeField] private AudioSource ambientNight;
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

    public IEnumerator FadeOutAmbient(float duration)
    {
        float initialVolume = ambient.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            ambient.volume = Mathf.Lerp(
                initialVolume, 0f, elapsed / duration
            );

            yield return null;
        }

        ambient.Stop();
        ambient.volume = initialVolume;
    }

    public IEnumerator FadeInNightAmbient(float duration)
    {
        float targetVolume = ambientNight.volume;
        float elapsed = 0f;

        ambientNight.volume = 0f;
        ambientNight.Play();

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            ambientNight.volume = Mathf.Lerp(
                0f, targetVolume, elapsed / duration
            );

            yield return null;
        }

        ambientNight.volume = targetVolume;
    }

    public IEnumerator FadeOutNightAmbient(float duration)
    {
        if (ambientNight == null)
            yield break;

        float initialVolume = ambientNight.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            ambientNight.volume = Mathf.Lerp(
                initialVolume, 0f, elapsed / duration
            );

            yield return null;
        }

        ambientNight.volume = 0f;
        ambientNight.Stop();
        ambientNight.volume = initialVolume;
    }
}