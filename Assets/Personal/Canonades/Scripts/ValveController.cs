using UnityEngine;
using UnityEngine.Events;

public class ValveController : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private Transform wheel;

    [Header("Valve Settings")]
    [SerializeField] private Vector3 rotationAxis = Vector3.right;
    [SerializeField] private float requiredTurns = 3f;
    [SerializeField] private float rotationSensitivity = 1f;
    [SerializeField] private float maxInteractionDistance = 2f;
    [SerializeField] private bool invertRotation = false;

    [Header("Events")]
    public UnityEvent onValveCompleted;

    private Quaternion initialRotation;
    private Vector3 previousDirection;
    private float currentRotation;
    private bool isDragging;
    private bool isCompleted;

    public bool IsCompleted => isCompleted;

    public float Progress =>
        Mathf.Clamp01(currentRotation / (requiredTurns * 360f));

    private void Awake()
    {
        initialRotation = wheel.localRotation;
    }

    public bool CanInteract(HorrorPlayerController player)
    {
        return player != null &&
               !isCompleted &&
               !player.HasItemInHand &&
               wheel != null;
    }

    public void OnInteractStart(
        HorrorPlayerController player, RaycastHit hit)
    {
        if (!CanInteract(player))
            return;

        if (TryGetDirection(player, out previousDirection))
            isDragging = true;
    }

    public void OnInteractHold(
        HorrorPlayerController player, Vector2 mouseDelta)
    {
        if (!isDragging || isCompleted)
            return;

        Transform cam = player.GetRayOrigin();

        if (Vector3.Distance(cam.position, wheel.position)
            > maxInteractionDistance)
        {
            player.ForceEndInteraction();
            return;
        }

        if (!TryGetDirection(player, out Vector3 direction))
            return;

        Vector3 worldAxis =
            wheel.TransformDirection(rotationAxis).normalized;

        float angle = Vector3.SignedAngle(
            previousDirection,
            direction,
            worldAxis
        );

        previousDirection = direction;

        if (Mathf.Abs(angle) > 90f)
            return;

        if (invertRotation)
            angle = -angle;

        currentRotation += angle * rotationSensitivity;

        currentRotation = Mathf.Clamp(
            currentRotation,
            0f,
            requiredTurns * 360f
        );

        float visualRotation = invertRotation
            ? -currentRotation
            : currentRotation;

        wheel.localRotation = initialRotation *
            Quaternion.AngleAxis(
                visualRotation,
                rotationAxis.normalized
            );

        if (currentRotation >= requiredTurns * 360f)
        {
            isCompleted = true;
            isDragging = false;

            player.ForceEndInteraction();
            onValveCompleted?.Invoke();
        }
    }

    private bool TryGetDirection(
        HorrorPlayerController player,
        out Vector3 direction)
    {
        direction = Vector3.zero;

        Transform cam = player.GetRayOrigin();

        if (cam == null)
            return false;

        Vector3 axis =
            wheel.TransformDirection(rotationAxis).normalized;

        Plane plane = new Plane(axis, wheel.position);
        Ray ray = new Ray(cam.position, cam.forward);

        if (!plane.Raycast(ray, out float distance))
            return false;

        Vector3 point = ray.GetPoint(distance);

        direction = Vector3.ProjectOnPlane(
            point - wheel.position,
            axis
        );

        if (direction.sqrMagnitude < 0.0001f)
            return false;

        direction.Normalize();

        return true;
    }

    public void OnInteractEnd(HorrorPlayerController player)
    {
        isDragging = false;
    }

    public void OnHoverEnter() { }

    public void OnHoverExit() { }
}