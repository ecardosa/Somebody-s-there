using UnityEngine;

public class SteeringWheelController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform car;
    [SerializeField] private Transform steeringWheel;

    [Header("Steering Settings")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up;
    [SerializeField] private float maxSteeringAngle = 90f;
    [SerializeField] private float steeringMultiplier = 3f;
    [SerializeField] private float smoothSpeed = 5f;

    private Quaternion originalRotation;
    private Vector3 previousForward;
    private float currentAngle;

    private void Start()
    {
        originalRotation = steeringWheel.localRotation;
        previousForward = car.forward;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f)
            return;

        float directionChange = Vector3.SignedAngle(
            previousForward,
            car.forward,
            car.up
        );

        float turnSpeed = directionChange / Time.deltaTime;

        float targetAngle = Mathf.Clamp(
            turnSpeed * steeringMultiplier,
            -maxSteeringAngle,
            maxSteeringAngle
        );

        currentAngle = Mathf.Lerp(
            currentAngle,
            targetAngle,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );

        steeringWheel.localRotation =
            originalRotation *
            Quaternion.AngleAxis(currentAngle, rotationAxis.normalized);

        previousForward = car.forward;
    }
}