using UnityEngine;

public class RearDoorInteractionController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private HorrorPlayerController playerController;
    [SerializeField] private DayNightController dayNightController;
    [SerializeField] private IntroAudioManager introAudioManager;

    [Header("Door Settings")]
    [SerializeField] private float openAngle = 70f;
    [SerializeField] private float doorSpeed = 3f;
    [SerializeField] private float interactionDistance = 2.5f;

    [Header("Interior Lighting")]
    [SerializeField] private Light interiorLight;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    private bool isOpen = false;

    private void Awake()
    {
        closedRotation = transform.localRotation;

        openRotation = closedRotation *
            Quaternion.AngleAxis(openAngle, Vector3.up);
    }

    private void Update()
    {
        HandleInteraction();
        AnimateDoor();
    }

    private void HandleInteraction()
    {
        if (!dayNightController.IsNight)
            return;

        if (!playerController.enabled)
            return;

        if (!Input.GetMouseButtonDown(0))
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(ray, out RaycastHit hit,
    interactionDistance, Physics.DefaultRaycastLayers,
    QueryTriggerInteraction.Ignore))
        {
            Debug.Log("Objecte detectat: " + hit.transform.name);

            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                Debug.Log("Porta posterior detectada!");
                ToggleDoor();
            }
        }
        else
        {
            Debug.Log("Cap objecte detectat");
        }
    }

    private void ToggleDoor()
    {
        isOpen = !isOpen;

        interiorLight.enabled = isOpen;

        if (isOpen)
        {
            introAudioManager.PlayDoorOpen();
        }
        else
        {
            introAudioManager.PlayDoorClose();
        }
    }

    private void AnimateDoor()
    {
        Quaternion targetRotation =
            isOpen ? openRotation : closedRotation;

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            1f - Mathf.Exp(-doorSpeed * Time.deltaTime)
        );
    }
}