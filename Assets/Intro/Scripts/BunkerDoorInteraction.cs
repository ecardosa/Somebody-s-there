using UnityEngine;

public class BunkerDoorInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private HorrorPlayerController playerController;
    [SerializeField] private DayNightController dayNightController;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 2.5f;

    [Header("Scene Transition")]
    [SerializeField] private string destinationScene = "TestPlanta1_V2";
    [SerializeField] private bool showGameTitle = true;

    private void Update()
    {
        // Nomes podem entrar de nit i amb la llanterna.
        if (!dayNightController.IsNight || !playerController.hasFlashlight)
            return;

        if (!playerController.enabled ||
            playerController.IsControlLocked)
            return;

        if (SceneTransitionManager.Instance == null ||
            SceneTransitionManager.Instance.IsTransitioning)
            return;

        if (!Input.GetMouseButtonDown(0))
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                EnterBunker();
            }
        }
    }

    private void EnterBunker()
    {
        if (!Application.CanStreamedLevelBeLoaded(destinationScene))
        {
            Debug.LogError("Escena no disponible: " + destinationScene);
            return;
        }

        // Guardem l'estat de la llanterna.
        SceneTransitionManager.Instance.SaveFlashlightState(
            playerController);

        // Bloquegem els controls del jugador.
        playerController.SetControlLocked(true);

        // Iniciem la transicio.
        SceneTransitionManager.Instance.LoadScene(
            destinationScene, showGameTitle);
    }
}