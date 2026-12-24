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

    private float currentMaxYaw;
    private float yaw;
    private Quaternion originalRotation;

    private void Awake()
    {
        originalRotation = cameraPivot.localRotation;
        currentMaxYaw = maxYaw;
    }

    private void OnEnable()
    {
        yaw = 0f;
        currentMaxYaw = maxYaw;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleCameraLook();
    }

    // Limita temporalment el gir horitzontal a ±newMaxYaw graus des del centre.
    public void SetYawLimit(float newMaxYaw)
    {
        currentMaxYaw = Mathf.Max(0f, newMaxYaw);
        yaw = Mathf.Clamp(yaw, -currentMaxYaw, currentMaxYaw);
    }

    // Restaura el límit horitzontal original configurat a l'Inspector (maxYaw).
    public void ResetYawLimit()
    {
        currentMaxYaw = maxYaw;
    }

    private void HandleCameraLook()
    {
        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;

        yaw += mouseX;
        yaw = Mathf.Clamp(yaw, -currentMaxYaw, currentMaxYaw);

        Quaternion targetRotation =
            originalRotation * Quaternion.Euler(0f, yaw, 0f);

        cameraPivot.localRotation = Quaternion.Slerp(
            cameraPivot.localRotation,
            targetRotation,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );
    }
}