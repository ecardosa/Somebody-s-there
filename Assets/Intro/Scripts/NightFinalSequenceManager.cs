using System.Collections;
using UnityEngine;

public class NightFinalSequenceManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private CarInteractionController carInteractionController;
    [SerializeField] private CarPlayerController carPlayerController;
    [SerializeField] private RearDoorInteractionController flashlightDoor;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform tunnelDoorPoint;

    [Header("Scream Audio (3D)")]
    [SerializeField] private AudioSource screamAudioSource;
    [SerializeField] private float screamDelay = 6f;
    [SerializeField] private float dialogueAfterScreamDelay = 1.2f;

    [Header("Impact Audio (2D)")]
    [SerializeField] private AudioClip impactClip;
    [Range(0f, 1f)]
    [SerializeField] private float impactVolume = 1f;

    [Header("Scream Camera Lock")]
    [Tooltip("Segons d'espera després de 'Vale, no tardis.' abans de bloquejar la càmera al con frontal.")]
    [SerializeField] private float cameraLockDelay = 1.5f;
    [Tooltip("Obertura total del con horitzontal davant del cotxe (90 = ±45° cap a cada costat).")]
    [SerializeField] private float screamWaitConeAngle = 90f;

    [Header("Dialogues")]
    [SerializeField] private string afterScreamDialogue = "prota_nit_crit";
    [SerializeField] private string afterExitDialogue = "prota_nit_sortir";
    [SerializeField] private string afterFlashlightDialogue = "prota_nit_llanterna";
    [SerializeField] private string tunnelApproachDialogue = "prota_nit_tunel";

    [Header("Tunnel Proximity")]
    [SerializeField] private float tunnelTriggerDistance = 5f;

    [Header("Tunnel Door Event")]
    [Tooltip("L'objecte PortaTunel_Pivot que girarà per obrir/tancar la porta.")]
    [SerializeField] private Transform tunnelDoorPivot;
    [Tooltip("Punt a l'entrada del túnel des d'on es mesuren els 5 metres per tancar la porta.")]
    [SerializeField] private Transform tunnelCloseTriggerPoint;
    [SerializeField] private float tunnelCloseDistance = 5f;
    [Tooltip("Angle d'obertura en graus (canvia el signe a negatiu si s'obre cap al costat contrari).")]
    [SerializeField] private float tunnelDoorOpenAngle = 75f;
    [Tooltip("Velocitat amb què es tanca la porta (valors alts = cop de porta més ràpid).")]
    [SerializeField] private float tunnelDoorCloseSpeed = 6f;
    [Tooltip("Opcional: so 3D de la porta tancant-se (es reprodueix a la posició de la porta).")]
    [SerializeField] private AudioClip tunnelDoorCloseClip;
    [Range(0f, 1f)]
    [SerializeField] private float tunnelDoorCloseVolume = 1f;

    private Quaternion tunnelDoorClosedRot;
    private Quaternion tunnelDoorOpenRot;
    private bool isTunnelDoorOpen = false;
    private bool hasClosedTunnelDoor = false;

    private bool hasStartedScreamSequence = false;
    private bool hasExitedCarAtNight = false;
    private bool hasTriggeredTunnelDialogue = false;

    private void Awake()
    {
        if (tunnelDoorPivot != null)
        {
            tunnelDoorClosedRot = tunnelDoorPivot.localRotation;
            tunnelDoorOpenRot = tunnelDoorClosedRot * Quaternion.AngleAxis(tunnelDoorOpenAngle, Vector3.up);
        }
    }

    private void Update()
    {
        if (!hasExitedCarAtNight || playerTransform == null)
            return;

        // 1. Tancament de la porta en acostar-se al punt de l'entrada del túnel.
        if (isTunnelDoorOpen && !hasClosedTunnelDoor && tunnelCloseTriggerPoint != null)
        {
            float closeDist = Vector3.Distance(
                playerTransform.position,
                tunnelCloseTriggerPoint.position
            );

            if (closeDist <= tunnelCloseDistance)
            {
                hasClosedTunnelDoor = true;
                StartCoroutine(CloseTunnelDoorRoutine());
            }
        }

        // 2. Diàleg en acostar-se a la porta del túnel.
        if (!hasTriggeredTunnelDialogue && tunnelDoorPoint != null)
        {
            float distance = Vector3.Distance(
                playerTransform.position,
                tunnelDoorPoint.position
            );

            if (distance <= tunnelTriggerDistance)
            {
                hasTriggeredTunnelDialogue = true;
                PlayTimedDialogue(tunnelApproachDialogue);
            }
        }
    }

    // 1. Es crida just quan acaba el diàleg "Vale, no tardis."
    public void StartScreamCountdown()
    {
        if (hasStartedScreamSequence)
            return;

        hasStartedScreamSequence = true;
        StartCoroutine(ScreamSequenceRoutine());
    }

    private IEnumerator ScreamSequenceRoutine()
    {
        // 1. Deixem 1.5s de marge perquè el jugador vegi el Novio aixecar-se i marxar.
        float lockWait = Mathf.Clamp(cameraLockDelay, 0f, screamDelay);
        if (lockWait > 0f)
        {
            yield return new WaitForSeconds(lockWait);
        }

        // 2. Bloquegem la càmera en un con horitzontal frontal (90° totals = ±45°).
        if (carPlayerController != null)
        {
            carPlayerController.SetYawLimit(screamWaitConeAngle * 0.5f);
        }

        // 3. Esperem la resta del temps fins a completar screamDelay (6s totals).
        float remainingScreamWait = screamDelay - lockWait;
        if (remainingScreamWait > 0f)
        {
            yield return new WaitForSeconds(remainingScreamWait);
        }

        // Reproduïm CRIT.mp3 en 3D des del punt darrere el cotxe.
        if (screamAudioSource != null)
        {
            screamAudioSource.spatialBlend = 1f;
            screamAudioSource.Play();
        }

        // Reproduïm IMPACTE.mp3 en off (2D) al mateix instant.
        Play2DImpactSound();
        // Obrim la porta del tunel.
        OpenTunnelDoorInstant();

        // Petita pausa dramàtica perquè se senti el crit abans de reaccionar.
        if (dialogueAfterScreamDelay > 0f)
        {
            yield return new WaitForSeconds(dialogueAfterScreamDelay);
        }

        // "Carinyo?" (2.5s)
        PlayTimedDialogue(afterScreamDialogue);

        // Esperem fins que acabi completament el diàleg "Carinyo?".
        if (dialogueManager != null)
        {
            yield return new WaitWhile(() => dialogueManager.IsDialoguePlaying);
        }
        else
        {
            yield return new WaitForSeconds(2.5f);
        }

        // Restaurem el gir complet dins del cotxe i permetem sortir.
        if (carPlayerController != null)
        {
            carPlayerController.ResetYawLimit();
        }

        if (carInteractionController != null)
        {
            carInteractionController.UnlockCarExit();
        }
    }

    // 2. Es crida quan el jugador acaba de sortir del cotxe de nit.
    public void OnNightCarExited()
    {
        hasExitedCarAtNight = true;
        StartCoroutine(NightExitRoutine());
    }

    private IEnumerator NightExitRoutine()
    {
        // "Carinyo? On ets? Què ha passat?" (2.5s) + "Millor agafo la llanterna." (2.5s)
        PlayTimedDialogue(afterExitDialogue);

        // Quan apareix el pensament de la llanterna, desbloquegem la porta posterior.
        yield return new WaitForSeconds(2.5f);

        if (flashlightDoor != null)
        {
            flashlightDoor.UnlockDoor();
        }
    }

    // 3. Es crida quan el jugador agafa la llanterna.
    public void OnFlashlightPickedUp()
    {
        PlayTimedDialogue(afterFlashlightDialogue);
    }

    private void PlayTimedDialogue(string dialogueName)
    {
        if (dialogueManager == null || string.IsNullOrWhiteSpace(dialogueName))
            return;

        if (dialogueManager.IsDialoguePlaying)
        {
            dialogueManager.EndDialogue();
        }

        dialogueManager.StartDialogue(dialogueName);
    }

    private void Play2DImpactSound()
    {
        if (impactClip == null)
            return;

        GameObject tempAudio = new GameObject("TempImpact2D");
        AudioSource src = tempAudio.AddComponent<AudioSource>();
        src.clip = impactClip;
        src.volume = impactVolume;
        src.spatialBlend = 0f; // 0 = so 100% 2D (en off)
        src.Play();

        Destroy(tempAudio, impactClip.length + 0.1f);
    }

    private void OpenTunnelDoorInstant()
    {
        if (tunnelDoorPivot == null)
            return;

        tunnelDoorPivot.localRotation = tunnelDoorOpenRot;
        isTunnelDoorOpen = true;
    }

    private IEnumerator CloseTunnelDoorRoutine()
    {
        if (tunnelDoorPivot == null)
            yield break;

        if (tunnelDoorCloseClip != null)
        {
            AudioSource.PlayClipAtPoint(
                tunnelDoorCloseClip,
                tunnelDoorPivot.position,
                tunnelDoorCloseVolume
            );
        }

        while (Quaternion.Angle(tunnelDoorPivot.localRotation, tunnelDoorClosedRot) > 0.5f)
        {
            tunnelDoorPivot.localRotation = Quaternion.Slerp(
                tunnelDoorPivot.localRotation,
                tunnelDoorClosedRot,
                1f - Mathf.Exp(-tunnelDoorCloseSpeed * Time.deltaTime)
            );

            yield return null;
        }

        tunnelDoorPivot.localRotation = tunnelDoorClosedRot;
        isTunnelDoorOpen = false;
    }
}