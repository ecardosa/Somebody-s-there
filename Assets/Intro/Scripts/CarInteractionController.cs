using UnityEngine;
using UnityEngine.Splines;
using System.Collections;
using UnityEngine.Events;

public class CarInteractionController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform driverDoor;
    [SerializeField] private SplineAnimate splineAnimate;
    [SerializeField] private Camera playerCamera;

    [Header("Door Settings")]
    [SerializeField] private float openAngle = 70f;
    [SerializeField] private float doorSpeed = 3f;

    [Header("Player References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private CarPlayerController carPlayerController;
    [SerializeField] private HorrorPlayerController horrorPlayerController;

    [Header("Exit Points")]
    [SerializeField] private Transform exitLean;
    [SerializeField] private Transform exitOutside;
    [SerializeField] private Transform exitFeet;

    [Header("Exit Animation")]
    [SerializeField] private float doorOpenTime = 0.8f;
    [SerializeField] private float leanTime = 0.6f;
    [SerializeField] private float outsideTime = 0.8f;
    [SerializeField] private float standTime = 0.7f;

    [SerializeField] private CharacterController characterController;

    private bool isExiting = false;
    private bool hasExited = false;
    private Transform initialPlayerParent;
    private Vector3 initialPlayerLocalPos;
    private Quaternion initialPlayerLocalRot;
    private Vector3 initialPlayerLocalScale;

    private Vector3 initialPivotLocalPos;
    private Quaternion initialPivotLocalRot;
    private Vector3 initialPivotLocalScale;

    private Vector3 initialCameraLocalPos;
    private Quaternion initialCameraLocalRot;
    private Vector3 initialCameraLocalScale;

    private bool canExitCar = true;
    private bool hasDoneFirstExit = false;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2f;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    private bool isDoorOpen = false;
    private bool isParked = false;

    [Header("Audio")]
    [SerializeField] private IntroAudioManager introAudioManager;

    [Header("Dialogue")]
    [SerializeField] private DialogueTrigger carArrivalDialogue;

    [Header("Playable Limits")]
    [SerializeField] private GameObject LimitsJugables;

    [Header("Novio Settings")]
    [SerializeField] private NovioController novioController;
    
    [Header("Night Events")]
    [SerializeField] private UnityEvent onNightCarExited;


    private void Awake()
    {
        closedRotation = driverDoor.localRotation;

        openRotation = closedRotation *
            Quaternion.AngleAxis(openAngle, Vector3.up);

        // Guardem l'estat exacte del jugador dins del cotxe per poder-hi tornar de nit.
        initialPlayerParent = player.parent;
        initialPlayerLocalPos = player.localPosition;
        initialPlayerLocalRot = player.localRotation;
        initialPlayerLocalScale = player.localScale;

        initialPivotLocalPos = cameraPivot.localPosition;
        initialPivotLocalRot = cameraPivot.localRotation;
        initialPivotLocalScale = cameraPivot.localScale;

        initialCameraLocalPos = playerCamera.transform.localPosition;
        initialCameraLocalRot = playerCamera.transform.localRotation;
        initialCameraLocalScale = playerCamera.transform.localScale;
    }

    private void Update()
    {
        CheckCarArrival();
        HandleInteraction();
        AnimateDoor();
    }

    private void CheckCarArrival()
    {
        if (!isParked && splineAnimate.NormalizedTime >= 1f)
        {
            isParked = true;

            introAudioManager.StopCarRadio();

            // Reproduïm el diàleg d'arribada.
            if (carArrivalDialogue != null)
            {
                carArrivalDialogue.TriggerDialogue();
            }

            Debug.Log("El cotxe ha arribat al mirador.");
        }
    }

    private void HandleInteraction()
    {
        if (!isParked || !canExitCar || isExiting || hasExited ||
            !playerCamera.isActiveAndEnabled)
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
            if (hit.transform == driverDoor ||
                hit.transform.IsChildOf(driverDoor))
            {
                StartCoroutine(ExitCar());
            }
        }
        
    }

    private void AnimateDoor()
    {
        Quaternion targetRotation = isDoorOpen
            ? openRotation
            : closedRotation;

        driverDoor.localRotation = Quaternion.Slerp(
            driverDoor.localRotation,
            targetRotation,
            1f - Mathf.Exp(-doorSpeed * Time.deltaTime)
        );
    }

    public void OpenDoor()
    {
        isDoorOpen = true;
        introAudioManager.PlayDoorOpen();
    }

    public void CloseDoor()
    {
        isDoorOpen = false;
        introAudioManager.PlayDoorClose();
    }

    private IEnumerator ExitCar()
    {
        isExiting = true;

        carPlayerController.enabled = false;

        OpenDoor();

        if (!hasDoneFirstExit)
        {
            introAudioManager.PlayAmbient();
        }

        yield return new WaitForSeconds(doorOpenTime);

        Vector3 standingPosition = exitFeet.position +
            Vector3.up * (horrorPlayerController.standingCameraY + 1f);

        Quaternion standingRotation = Quaternion.Euler(
            0f, exitFeet.eulerAngles.y, 0f
        );

        Vector3[] positions =
        {
        cameraPivot.position,
        exitLean.position,
        exitOutside.position,
        standingPosition
    };

        Quaternion[] rotations =
        {
        cameraPivot.rotation,
        exitLean.rotation,
        exitOutside.rotation,
        standingRotation
    };

        float duration = leanTime + outsideTime + standTime;

        yield return AnimateExitPath(
            positions, rotations, duration
        );
        
        if (!hasDoneFirstExit && novioController != null)
        {
            novioController.TeleportOutsideCar();
        }

        CloseDoor();

        yield return new WaitForSeconds(doorOpenTime);

        EnableWalking();

        hasExited = true;
        isExiting = false;
    }

    private IEnumerator AnimateExitPath(
    Vector3[] positions,
    Quaternion[] rotations,
    float duration)
    {
        float elapsed = 0f;

        int segments = positions.Length - 1;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);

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

            cameraPivot.position = CatmullRom(
                p0, p1, p2, p3, t
            );

            cameraPivot.rotation = Quaternion.Slerp(
                rotations[segment],
                rotations[segment + 1],
                t
            );

            yield return null;
        }

        cameraPivot.position = positions[positions.Length - 1];
        cameraPivot.rotation = rotations[rotations.Length - 1];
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

    private void EnableWalking()
    {
        // Desvinculem el jugador del cotxe.
        player.SetParent(null, true);

        // Recuperem l'escala normal.
        player.localScale = Vector3.one;

        // Situem els peus del jugador.
        player.position = exitFeet.position;

        player.rotation = Quaternion.Euler(
            0f, exitFeet.eulerAngles.y, 0f
        );

        // El jugador encara no té la llanterna.
        horrorPlayerController.hasFlashlight = false;

        // Reiniciem els valors del controlador.
        horrorPlayerController.ResetPlayerControl();

        playerCamera.transform.localPosition =
            new Vector3(0f, 1f, 0f);

        playerCamera.transform.localRotation =
            Quaternion.identity;

        // Recuperem el moviment a peu.
        characterController.enabled = true;
        horrorPlayerController.enabled = true;

        if (LimitsJugables != null)
        {
            LimitsJugables.SetActive(true);
        }

        if (!hasDoneFirstExit)
        {
            if (novioController != null)
            {
                novioController.StartAfterCarDialogue();
            }

            hasDoneFirstExit = true;
        }
        else
        {
            onNightCarExited?.Invoke();
        }
    }

    // Torna el jugador al seient del conductor durant el fos a negre de la nit.
    public void PlacePlayerInCarForNight()
    {
        characterController.enabled = false;
        horrorPlayerController.enabled = false;

        player.SetParent(initialPlayerParent, false);
        player.localPosition = initialPlayerLocalPos;
        player.localRotation = initialPlayerLocalRot;
        player.localScale = initialPlayerLocalScale;

        cameraPivot.localPosition = initialPivotLocalPos;
        cameraPivot.localRotation = initialPivotLocalRot;
        cameraPivot.localScale = initialPivotLocalScale;

        playerCamera.transform.localPosition = initialCameraLocalPos;
        playerCamera.transform.localRotation = initialCameraLocalRot;
        playerCamera.transform.localScale = initialCameraLocalScale;

        isExiting = false;
        hasExited = false;
        canExitCar = false;

        // Reactivem el controlador del cotxe (només moviment horitzontal).
        carPlayerController.enabled = true;
    }

    // Permet sortir del cotxe.
    public void UnlockCarExit()
    {
        canExitCar = true;
    }
}