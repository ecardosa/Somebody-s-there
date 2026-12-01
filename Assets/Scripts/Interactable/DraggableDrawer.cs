using UnityEngine;

public class DraggableDrawer : MonoBehaviour, IInteractable
{
    [Header("Configuració del Calaix")]
    [Tooltip("Eix local (en l'espai del pare del calaix) cap on s'obre. Normalment (0,0,1) o (0,0,-1).")]
    public Vector3 slideAxis = new Vector3(0f, 0f, 1f);

    [Tooltip("Distància màxima d'obertura en metres.")]
    public float maxOpenDistance = 0.45f;

    [Tooltip("Multiplicador de sensibilitat (1 = seguiment 1:1 amb la càmera).")]
    public float dragSensitivity = 1.15f;

    [Tooltip("Suavitzat del lliscament.")]
    public float smoothTime = 0.06f;

    [Tooltip("Distància màxima abans de deixar anar el calaix automàticament.")]
    public float maxDragDistance = 3.2f;

    [Tooltip("Opcional: bloqueja el calaix (p. ex. amb clau).")]
    public bool isLocked = false;

    [Header("Àudio Opcional")]
    public AudioSource slideAudioSource;

    private Vector3 closedLocalPos;
    private float targetDistance = 0f;
    private float currentDistance = 0f;
    private float distanceVelocity = 0f;

    // Variables de seguiment amb la càmera
    private Vector3 initialGrabPoint;
    private float grabDistance;
    private float initialOpenDistance;
    private bool isDragging = false;

    private void Awake()
    {
        closedLocalPos = transform.localPosition;
        slideAxis = slideAxis.normalized;
    }

    private void Update()
    {
        currentDistance = Mathf.SmoothDamp(currentDistance, targetDistance, ref distanceVelocity, smoothTime);
        transform.localPosition = closedLocalPos + slideAxis * currentDistance;

        if (slideAudioSource != null)
        {
            float speed = Mathf.Abs(distanceVelocity);
            if (speed > 0.05f && !slideAudioSource.isPlaying)
            {
                slideAudioSource.Play();
            }
            slideAudioSource.volume = Mathf.Clamp01(speed / 1.5f);
        }
    }

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null) return false;
        if (player.blockDoorsAndDrawersWhenHoldingItem && player.HasItemInHand) return false;
        return true;
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(HorrorPlayerController player, RaycastHit hit)
    {
        if (isLocked || !CanInteract(player)) return;

        Transform cam = player.GetRayOrigin();
        if (cam == null) return;

        grabDistance = Vector3.Distance(cam.position, hit.point);
        initialGrabPoint = hit.point;
        initialOpenDistance = targetDistance;
        isDragging = true;
    }

    public void OnInteractHold(HorrorPlayerController player, Vector2 mouseDelta)
    {
        if (!isDragging || isLocked) return;

        Transform cam = player.GetRayOrigin();
        if (cam == null) return;

        if (Vector3.Distance(cam.position, transform.position) > maxDragDistance)
        {
            player.ForceEndInteraction();
            return;
        }

        // Calculem el desplaçament del punt de la càmera projectat sobre l'eix del carril
        Vector3 currentHandPoint = cam.position + cam.forward * grabDistance;
        Vector3 worldDelta = currentHandPoint - initialGrabPoint;

        Vector3 worldSlideDir = transform.parent != null
            ? transform.parent.TransformDirection(slideAxis).normalized
            : slideAxis.normalized;

        float projectedMovement = Vector3.Dot(worldDelta, worldSlideDir) * dragSensitivity;
        targetDistance = Mathf.Clamp(initialOpenDistance + projectedMovement, 0f, maxOpenDistance);
    }

    public void OnInteractEnd(HorrorPlayerController player)
    {
        isDragging = false;
    }
}