using System.Collections;
using UnityEngine;

public class NightFinalSequenceManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private CarInteractionController carInteractionController;
    [SerializeField] private RearDoorInteractionController flashlightDoor;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform tunnelDoorPoint;

    [Header("Scream Audio (3D)")]
    [SerializeField] private AudioSource screamAudioSource;
    [SerializeField] private float screamDelay = 10f;
    [SerializeField] private float dialogueAfterScreamDelay = 1.2f;

    [Header("Dialogues")]
    [SerializeField] private string afterScreamDialogue = "prota_nit_crit";
    [SerializeField] private string afterExitDialogue = "prota_nit_sortir";
    [SerializeField] private string afterFlashlightDialogue = "prota_nit_llanterna";
    [SerializeField] private string tunnelApproachDialogue = "prota_nit_tunel";

    [Header("Tunnel Proximity")]
    [SerializeField] private float tunnelTriggerDistance = 5f;

    private bool hasStartedScreamSequence = false;
    private bool hasExitedCarAtNight = false;
    private bool hasTriggeredTunnelDialogue = false;

    private void Update()
    {
        if (!hasExitedCarAtNight || hasTriggeredTunnelDialogue)
            return;

        if (playerTransform == null || tunnelDoorPoint == null)
            return;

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
        // Esperem exactament 10 segons des de "Vale, no tardis."
        yield return new WaitForSeconds(screamDelay);

        // Reproduïm CRIT.mp3 en 3D des del punt darrere el cotxe.
        if (screamAudioSource != null)
        {
            screamAudioSource.spatialBlend = 1f;
            screamAudioSource.Play();
        }

        // Petita pausa dramàtica perquè se senti el crit abans de reaccionar.
        if (dialogueAfterScreamDelay > 0f)
        {
            yield return new WaitForSeconds(dialogueAfterScreamDelay);
        }

        // "Carinyo?" (2.5s)
        PlayTimedDialogue(afterScreamDialogue);

        // Esperem que acabi el diàleg i permetem sortir del cotxe.
        yield return new WaitForSeconds(2.5f);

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

        // Si encara hi havia un diàleg anterior en pantalla, el substituïm netament.
        if (dialogueManager.IsDialoguePlaying)
        {
            dialogueManager.EndDialogue();
        }

        dialogueManager.StartDialogue(dialogueName);
    }
}