using System.Collections;
using UnityEngine;

public class BenchInteractionController : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private HorrorPlayerController playerController;

    [Header("Sit Points")]
    [SerializeField] private Transform sitApproach;
    [SerializeField] private Transform sitSeated;
    [SerializeField] private Transform sitStanding;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2.5f;

    [Header("Animation Settings")]
    [SerializeField] private float sitDuration = 2f;
    [Header("Zoom Settings")]
    [SerializeField] private float zoomDelay = 1f;
    [SerializeField] private float zoomFOV = 45f;
    [SerializeField] private float zoomDuration = 4f;
    [SerializeField] private float zoomHoldTime = 1f;
    [Header("Fade Settings")]
    [SerializeField] private FadeController fadeController;
    [SerializeField] private float fadeOutDuration = 2f;
    [SerializeField] private float blackScreenDuration = 1f;
    [SerializeField] private float fadeInDuration = 2f;
    [Header("Day Night Settings")]
    [SerializeField] private DayNightController dayNightController;

    [Header("Stand Up Settings")]
    [SerializeField] private float nightHoldTime = 2f;
    [SerializeField] private float standDuration = 1.5f;

    [SerializeField] private CharacterController characterController;

    [Header("Audio")]
    [SerializeField] private IntroAudioManager introAudioManager;

    [Header("Unlock & Dialogue")]
    [SerializeField] private bool isUnlocked = false;
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Night Transition")]
    [SerializeField] private CarInteractionController carInteractionController;
    [SerializeField] private NovioController novioController;

    public void UnlockBench()
    {
        isUnlocked = true;
    }


    private float originalFOV;

    private bool isAnimating = false;
    private bool hasSat = false;

    private void Update()
    {
        HandleInteraction();
    }

    private void HandleInteraction()
    {
        if (!isUnlocked || isAnimating || hasSat || !playerController.enabled)
            return;

        if (isAnimating || hasSat || !playerController.enabled)
            return;

        if (!Input.GetMouseButtonDown(0))
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(ray, out RaycastHit hit,
            interactionDistance))
        {
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                StartCoroutine(SitDown());
            }
        }
    }

    private IEnumerator SitDown()
    {
        isAnimating = true;

        playerController.enabled = false;

        if (dialogueManager != null && dialogueManager.IsDialoguePlaying)
        {
            dialogueManager.EndDialogue();
        }

        Vector3[] positions =
        {
        playerCamera.transform.position,
        sitApproach.position,
        sitSeated.position
    };

        Quaternion[] rotations =
        {
        playerCamera.transform.rotation,
        sitApproach.rotation,
        sitSeated.rotation
    };

        yield return AnimateCameraPath(
            positions, rotations, sitDuration
        );

        // Contemplem el paisatge.
        yield return new WaitForSeconds(zoomDelay);

        // Zoom cinematogràfic.
        yield return AnimateZoom(zoomFOV, zoomDuration);

        // Mantenim la mirada.
        yield return new WaitForSeconds(zoomHoldTime);

        // Desapareix progressivament l'ambient de dia.
        StartCoroutine(
            introAudioManager.FadeOutAmbient(fadeOutDuration)
        );

        // Fos a negre.
        yield return fadeController.FadeOut(fadeOutDuration);

        // Canviem de dia a nit.
        dayNightController.SetNight();

        // Canviem de dia a nit.
        dayNightController.SetNight();

        // Restaurem el FOV original del zoom del banc.
        playerCamera.fieldOfView = originalFOV;

        // Col·loquem el jugador dins del cotxe i el Novio ajupit a la finestra.
        if (carInteractionController != null)
        {
            carInteractionController.PlacePlayerInCarForNight();
        }

        if (novioController != null)
        {
            novioController.TeleportToNightWindow();
        }

        // Comença progressivament l'ambient nocturn.
        StartCoroutine(
            introAudioManager.FadeInNightAmbient(
                blackScreenDuration + fadeInDuration
            )
        );

        // Mantenim la pantalla negra.
        yield return new WaitForSeconds(blackScreenDuration);

        // Recuperem la imatge ja dins del cotxe.
        yield return fadeController.FadeIn(fadeInDuration);

        // Comença el diàleg nocturn amb el Novio a la finestra.
        if (novioController != null)
        {
            novioController.StartNightCarDialogue();
        }

        hasSat = true;
        isAnimating = false;
    }

    private IEnumerator AnimateCameraPath(
        Vector3[] positions,
        Quaternion[] rotations,
        float duration)
    {
        float elapsed = 0f;
        int segments = positions.Length - 1;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / duration
            );

            progress = Mathf.SmoothStep(0f, 1f, progress);

            float pathProgress = progress * segments;

            int segment = Mathf.Min(
                Mathf.FloorToInt(pathProgress),
                segments - 1
            );

            float t = pathProgress - segment;

            Vector3 p0 = positions[Mathf.Max(segment - 1, 0)];
            Vector3 p1 = positions[segment];
            Vector3 p2 = positions[segment + 1];
            Vector3 p3 = positions[Mathf.Min(
                segment + 2, positions.Length - 1
            )];

            playerCamera.transform.position =
                CatmullRom(p0, p1, p2, p3, t);

            playerCamera.transform.rotation =
                Quaternion.Slerp(
                    rotations[segment],
                    rotations[segment + 1],
                    t
                );

            yield return null;
        }

        playerCamera.transform.position =
            positions[positions.Length - 1];

        playerCamera.transform.rotation =
            rotations[rotations.Length - 1];
    }

    private Vector3 CatmullRom(
        Vector3 p0,
        Vector3 p1,
        Vector3 p2,
        Vector3 p3,
        float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    private void Awake()
    {
        originalFOV = playerCamera.fieldOfView;
    }

    private IEnumerator AnimateZoom(
    float targetFOV,
    float duration)
    {
        float startFOV = playerCamera.fieldOfView;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            t = Mathf.SmoothStep(0f, 1f, t);

            playerCamera.fieldOfView = Mathf.Lerp(
                startFOV,
                targetFOV,
                t
            );

            yield return null;
        }

        playerCamera.fieldOfView = targetFOV;
    }

    private IEnumerator StandUp()
    {
        Vector3 startPosition = playerCamera.transform.position;
        Quaternion startRotation = playerCamera.transform.rotation;

        float startFOV = playerCamera.fieldOfView;
        float elapsed = 0f;

        while (elapsed < standDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / standDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            playerCamera.transform.position = Vector3.Lerp(
                startPosition,
                sitStanding.position,
                t
            );

            playerCamera.transform.rotation = Quaternion.Slerp(
                startRotation,
                sitStanding.rotation,
                t
            );

            playerCamera.fieldOfView = Mathf.Lerp(
                startFOV,
                originalFOV,
                t
            );

            yield return null;
        }

        playerCamera.transform.position = sitStanding.position;
        playerCamera.transform.rotation = sitStanding.rotation;
        playerCamera.fieldOfView = originalFOV;

        EnablePlayerControl();
    }

    private void EnablePlayerControl()
    {
        Transform player = playerController.transform;

        characterController.enabled = false;

        // Calculem la posició dels peus.
        float cameraHeight =
            playerController.standingCameraY + 1f;

        player.position = sitStanding.position -
            Vector3.up * cameraHeight;

        player.rotation = Quaternion.Euler(
            0f,
            sitStanding.eulerAngles.y,
            0f
        );

        // Restaurar el controlador original.
        playerController.ResetPlayerControl();

        // Restaurar la posició local de la càmera.
        playerCamera.transform.localPosition =
            new Vector3(0f, 1f, 0f);

        playerCamera.transform.localRotation =
            Quaternion.identity;

        characterController.enabled = true;
        playerController.enabled = true;
    }
}