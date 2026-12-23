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

    private float yaw;
    private Quaternion originalRotation;

    private void Awake()
    {
        originalRotation = cameraPivot.localRotation;
    }

    private void OnEnable()
    {
        yaw = 0f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleCameraLook();
    }

    private void HandleCameraLook()
    {
        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;

        yaw += mouseX;
        yaw = Mathf.Clamp(yaw, -maxYaw, maxYaw);

        Quaternion targetRotation =
            originalRotation * Quaternion.Euler(0f, yaw, 0f);

        cameraPivot.localRotation = Quaternion.Slerp(
            cameraPivot.localRotation,
            targetRotation,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );
    }
}