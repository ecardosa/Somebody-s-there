using UnityEngine;

public class CarPlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraPivot;

    [Header("Mouse Settings")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float smoothSpeed = 15f;

    [Header("Rotation Limits")]
    [SerializeField] private float maxYaw = 100f;
    [SerializeField] private float maxPitchUp = 45f;
    [SerializeField] private float maxPitchDown = 60f;


    private float yaw;
    private float pitch;

    private Quaternion originalRotation;

    private void Awake()
    {
        originalRotation = cameraPivot.localRotation;
    }

    private void OnEnable()
    {
        yaw = 0f;
        pitch = 0f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleCameraLook();
    }

    private void HandleCameraLook()
    {
        float mouseX = Input.GetAxisRaw("Mouse X")
            * mouseSensitivity;

        float mouseY = Input.GetAxisRaw("Mouse Y")
            * mouseSensitivity;

        yaw += mouseX;
        pitch -= mouseY;

        yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);

        pitch = Mathf.Clamp(
            pitch,
            -maxPitchUp,
            maxPitchDown
        );

        Quaternion targetRotation =
            originalRotation * Quaternion.Euler(pitch, yaw, 0f);

        cameraPivot.localRotation = Quaternion.Slerp(
            cameraPivot.localRotation,
            targetRotation,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );
    }
}