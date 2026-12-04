using UnityEngine;

public class FlashlightPickup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private HorrorPlayerController playerController;
    [SerializeField] private DayNightController dayNightController;

    [Header("Flashlight")]
    [SerializeField] private GameObject playerFlashlight;
    [SerializeField] private GameObject flashlightSpotlight;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2.5f;

    private void Update()
    {
        if (!dayNightController.IsNight)
            return;

        if (!playerController.enabled)
            return;

        if (playerController.hasFlashlight)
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
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                PickupFlashlight();
            }
        }
    }

    private void PickupFlashlight()
    {
        playerController.hasFlashlight = true;

        playerFlashlight.SetActive(true);
        flashlightSpotlight.SetActive(true);

        gameObject.SetActive(false);
    }
}