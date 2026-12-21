using System;
using System.Collections;
using UnityEngine;

public class BathroomStallEvent : ScriptedEvent
{
    [Header("Condició d'Activació (Clau)")]
    [Tooltip("Arrossega aquí la clau concreta del lavabo (opció més directa).")]
    public KeyItem targetKey;

    [Tooltip("Alternativa si deixes Target Key buit: s'activarà amb qualsevol KeyItem que tingui aquest Key Id.")]
    public string targetKeyId = "";

    [Tooltip("Retard breu en segons des que agafes la clau fins que l'stalker reacciona i obre la porta.")]
    public float delayAfterPickup = 0.15f;

    [Header("Stall Tancat i Respiració")]
    [Tooltip("Porta de l'stall on està amagat l'stalker.")]
    public DraggableDoor lockedStallDoor;

    [Tooltip("Bloqueja automàticament aquesta porta en començar l'escena.")]
    public bool lockStallOnStart = true;

    [Tooltip("Angle al qual s'obrirà la porta quan l'stalker surti (posa-ho negatiu si la porta gira en negatiu).")]
    public float openDoorAngle = 95f;

    [Tooltip("AudioSource en 3D col·locat dins l'stall tancat amb el clip de respiració.")]
    public AudioSource breathingAudioSource;

    [Tooltip("Durada del fade-out de la respiració just abans d'obrir la porta.")]
    public float breathingFadeOutDuration = 0.2f;

    [Header("Pertenència dins l'Stall (Opcional)")]
    [Tooltip("Objecte del nòvio dins l'stall. Si s'assigna i marques Hide Until Opened, només s'activarà quan l'stalker marxi (evita agafar-lo a través de la porta).")]
    public GameObject belongingItemInsideStall;
    public bool hideBelongingUntilOpened = false;

    [Tooltip("Model de l'enemic per veure els peus.")]
    public GameObject enemyInsideStall;

    [Header("So d'Obertura de la Porta")]
    [Tooltip("So brusc o de grinyol quan l'stalker obre la porta de l'stall.")]
    public AudioClip stallDoorOpenClip;
    [Range(0f, 1f)] public float stallDoorOpenVolume = 1f;

    [Tooltip("Retard entre el so d'obrir la porta i l'inici de les passes corrent.")]
    public float delayBeforeFootsteps = 0.25f;

    [Header("Passes Sortint de la Sala (Àudio 3D en moviment)")]
    [Tooltip("Punts del recorregut (Empty Objects): des de dins l'stall tancat fins fora de la porta del lavabo.")]
    public Transform[] footstepsPath;

    [Tooltip("Velocitat amb què es mou el so de les passes pel recorregut (m/s).")]
    public float footstepsRunSpeed = 5.5f;

    [Tooltip("Llista de clips de passes individuals (es reprodueixen aleatòriament mentre es mou).")]
    public AudioClip[] individualFootstepClips;

    [Tooltip("Temps entre cada passa si fas servir clips individuals.")]
    public float stepInterval = 0.28f;

    [Tooltip("Alternativa: si deixes Individual Footstep Clips buit, reprodueix aquest clip continu en loop durant el recorregut.")]
    public AudioClip continuousRunClip;

    [Range(0f, 1f)] public float footstepsVolume = 0.9f;
    public float audioMinDistance = 1.5f;
    public float audioMaxDistance = 18f;

    [Header("So Final Opcional (Sortida del Lavabo)")]
    [Tooltip("So opcional en arribar a l'últim punt del recorregut (ex: porta del lavabo tancant-se de cop).")]
    public AudioClip exitRoomDoorClip;
    [Range(0f, 1f)] public float exitRoomDoorVolume = 0.9f;

    private bool isSubscribedToPickup = false;

    protected override void OnEnable()
    {
        base.OnEnable();
        SubscribeToPickup();
    }

    protected override void Start()
    {
        base.Start();
        SubscribeToPickup();
        SetupInitialState();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        UnsubscribeFromPickup();
    }

    private void SetupInitialState()
    {
        if (HasPlayed) return;

        if (lockedStallDoor != null && lockStallOnStart)
        {
            lockedStallDoor.LockDoor();
        }

        if (breathingAudioSource != null)
        {
            breathingAudioSource.spatialBlend = 1f;
            breathingAudioSource.loop = true;
            if (!breathingAudioSource.isPlaying)
            {
                breathingAudioSource.Play();
            }
        }

        if (belongingItemInsideStall != null && hideBelongingUntilOpened)
        {
            belongingItemInsideStall.SetActive(false);
        }
    }

    private void SubscribeToPickup()
    {
        if (isSubscribedToPickup || ScriptedEventManager.Instance == null) return;

        ScriptedEventManager.Instance.OnItemPickedUp += HandleItemPickedUp;
        isSubscribedToPickup = true;
    }

    private void UnsubscribeFromPickup()
    {
        if (!isSubscribedToPickup || ScriptedEventManager.Instance == null) return;

        ScriptedEventManager.Instance.OnItemPickedUp -= HandleItemPickedUp;
        isSubscribedToPickup = false;
    }

    private void HandleItemPickedUp(PickupItem pickedItem)
    {
        if (pickedItem == null) return;

        bool matches = false;

        if (targetKey != null)
        {
            matches = pickedItem == targetKey;
        }
        else if (!string.IsNullOrWhiteSpace(targetKeyId) && pickedItem is KeyItem pickedKey)
        {
            matches = string.Equals(pickedKey.keyId.Trim(), targetKeyId.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        if (matches)
        {
            TryTrigger();
        }
    }

    protected override IEnumerator ExecuteEvent()
    {
        // 1. Pausa breu després d'agafar la clau
        if (delayAfterPickup > 0f)
        {
            yield return new WaitForSeconds(delayAfterPickup);
        }

        // 2. Aturar la respiració de dins de l'stall
        if (breathingAudioSource != null && breathingAudioSource.isPlaying)
        {
            yield return StartCoroutine(FadeOutAndStop(breathingAudioSource, breathingFadeOutDuration));
        }

        // 3. Activar l'objecte del nòvio si estava amagat fins que s'obrís
        if (belongingItemInsideStall != null && hideBelongingUntilOpened)
        {
            belongingItemInsideStall.SetActive(true);
        }

        // Amagem el model de l'enemic del stall
        if (enemyInsideStall != null)
        {
            enemyInsideStall.SetActive(false);
        }

        // 4. Desbloquejar i obrir la porta de l'stall tancat + so d'obertura
        Vector3 doorSoundPos = lockedStallDoor != null
            ? (lockedStallDoor.doorPivot != null ? lockedStallDoor.doorPivot.position : lockedStallDoor.transform.position)
            : transform.position;

        if (lockedStallDoor != null)
        {
            lockedStallDoor.SetDoorAngleByScript(openDoorAngle, unlockDoor: true, playUnlockSound: false);
        }

        if (stallDoorOpenClip != null)
        {
            PlayOneShot3D(stallDoorOpenClip, doorSoundPos, stallDoorOpenVolume);
        }

        /*if (breathingAudioSource != null)
        {
            breathingAudioSource.SetActive(false);
        }*/

        if (delayBeforeFootsteps > 0f)
        {
            yield return new WaitForSeconds(delayBeforeFootsteps);
        }

        // 5. Moure el so 3D de passes sortint del lavabo
        yield return StartCoroutine(PlayMovingFootstepsRoutine());
    }

    private IEnumerator PlayMovingFootstepsRoutine()
    {
        if (footstepsPath == null || footstepsPath.Length == 0) yield break;

        GameObject emitterObj = new GameObject("TempStalkerFootsteps3D");
        emitterObj.transform.position = footstepsPath[0].position;

        AudioSource emitterSource = emitterObj.AddComponent<AudioSource>();
        emitterSource.spatialBlend = 1f;
        emitterSource.rolloffMode = AudioRolloffMode.Logarithmic;
        emitterSource.minDistance = audioMinDistance;
        emitterSource.maxDistance = audioMaxDistance;
        emitterSource.playOnAwake = false;

        bool useIndividualClips = individualFootstepClips != null && individualFootstepClips.Length > 0;

        if (!useIndividualClips && continuousRunClip != null)
        {
            emitterSource.clip = continuousRunClip;
            emitterSource.volume = footstepsVolume;
            emitterSource.loop = true;
            emitterSource.Play();
        }

        float stepTimer = 0f;

        for (int i = 1; i < footstepsPath.Length; i++)
        {
            if (footstepsPath[i] == null) continue;

            Vector3 targetPos = footstepsPath[i].position;

            while (Vector3.Distance(emitterObj.transform.position, targetPos) > 0.05f)
            {
                emitterObj.transform.position = Vector3.MoveTowards(
                    emitterObj.transform.position,
                    targetPos,
                    footstepsRunSpeed * Time.deltaTime
                );

                if (useIndividualClips)
                {
                    stepTimer -= Time.deltaTime;
                    if (stepTimer <= 0f)
                    {
                        AudioClip clip = individualFootstepClips[UnityEngine.Random.Range(0, individualFootstepClips.Length)];
                        if (clip != null)
                        {
                            emitterSource.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
                            emitterSource.PlayOneShot(clip, footstepsVolume);
                        }
                        stepTimer = Mathf.Max(0.08f, stepInterval);
                    }
                }

                yield return null;
            }
        }

        if (!useIndividualClips && emitterSource.isPlaying)
        {
            yield return StartCoroutine(FadeOutAndStop(emitterSource, 0.25f));
        }

        // So final opcional en sortir del lavabo (p. ex. cop de porta)
        if (exitRoomDoorClip != null)
        {
            Vector3 exitPos = footstepsPath[footstepsPath.Length - 1] != null
                ? footstepsPath[footstepsPath.Length - 1].position
                : emitterObj.transform.position;

            PlayOneShot3D(exitRoomDoorClip, exitPos, exitRoomDoorVolume);
        }

        Destroy(emitterObj, 1f);
    }

    private IEnumerator FadeOutAndStop(AudioSource source, float duration)
    {
        if (source == null) yield break;

        float startVolume = source.volume;
        if (duration <= 0f)
        {
            source.Stop();
            source.volume = startVolume;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        source.Stop();
        source.volume = startVolume;
    }

    private void PlayOneShot3D(AudioClip clip, Vector3 position, float volume)
    {
        GameObject tempObj = new GameObject("TempBathroomAudio3D");
        tempObj.transform.position = position;

        AudioSource src = tempObj.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = audioMinDistance;
        src.maxDistance = audioMaxDistance;
        src.Play();

        Destroy(tempObj, clip.length + 0.1f);
    }

    private void OnDrawGizmosSelected()
    {
        if (footstepsPath == null || footstepsPath.Length < 2) return;

        Gizmos.color = Color.red;
        for (int i = 0; i < footstepsPath.Length; i++)
        {
            if (footstepsPath[i] == null) continue;
            Gizmos.DrawSphere(footstepsPath[i].position, 0.12f);

            if (i + 1 < footstepsPath.Length && footstepsPath[i + 1] != null)
            {
                Gizmos.DrawLine(footstepsPath[i].position, footstepsPath[i + 1].position);
            }
        }
    }
}