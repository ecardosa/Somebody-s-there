using UnityEngine;
using UnityEngine.Events;

public class CookiePickup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private HorrorPlayerController playerController;
    [SerializeField] private RearDoorInteractionController rearDoor;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2.5f;

    [Header("Events")]
    [SerializeField] private UnityEvent onCookiesPickedUp;

    private void Update()
    {
        if (playerController == null || !playerController.enabled)
            return;

        // Només es poden agafar si la porta del darrere està oberta.
        if (rearDoor != null && !rearDoor.IsOpen)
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
                PickupCookies();
            }
        }
    }

    private void PickupCookies()
    {
        onCookiesPickedUp?.Invoke();
        gameObject.SetActive(false);
    }
}