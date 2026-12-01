using UnityEngine;

public class DraggableDoor : MonoBehaviour, IInteractable
{
    [Header("Configuració de la Porta")]
    [Tooltip("Transform que gira (la frontissa). Si es deixa buit, gira aquest mateix objecte.")]
    public Transform doorPivot;

    [Tooltip("Angle mínim de rotació local Y (normalment 0 = tancada).")]
    public float minAngle = 0f;

    [Tooltip("Angle màxim d'obertura local Y (ex: 100 o -100 segons el sentit d'obertura).")]
    public float maxAngle = 100f;

    [Tooltip("Suavitzat del moviment perquè la porta tingui pes.")]
    public float smoothTime = 0.08f;

    [Tooltip("Distància màxima a la qual es deixa anar automàticament si t'allunyes.")]
    public float maxDragDistance = 3.5f;

    [Tooltip("Opcional: bloqueja la porta (p. ex. si necessita clau).")]
    public bool isLocked = false;

    [Header("Àudio Opcional")]
    public AudioSource creakAudioSource;

    private Quaternion closedLocalRotation;
    private float targetAngle;
    private float currentAngle;
    private float angleVelocity;

    // Variables de seguiment amb la càmera
    private Vector3 localGrabDir;
    private float grabDistance;
    private bool isDragging = false;

    private void Awake()
    {
        if (doorPivot == null) doorPivot = transform;
        closedLocalRotation = doorPivot.localRotation;

        // Assegurem que minAngle <= maxAngle
        if (minAngle > maxAngle)
        {
            (minAngle, maxAngle) = (maxAngle, minAngle);
        }
    }

    private void Update()
    {
        currentAngle = Mathf.SmoothDamp(currentAngle, targetAngle, ref angleVelocity, smoothTime);
        doorPivot.localRotation = closedLocalRotation * Quaternion.Euler(0f, currentAngle, 0f);

        if (creakAudioSource != null)
        {
            float speed = Mathf.Abs(angleVelocity);
            if (speed > 6f && !creakAudioSource.isPlaying)
            {
                creakAudioSource.Play();
            }
            creakAudioSource.volume = Mathf.Clamp01(speed / 120f);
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

        // Guardem la direcció local del punt on hem clicat respecte a la frontissa
        Vector3 worldOffset = hit.point - doorPivot.position;
        localGrabDir = Quaternion.Inverse(doorPivot.rotation) * worldOffset;
        localGrabDir.y = 0f;

        if (localGrabDir.sqrMagnitude < 0.001f)
        {
            localGrabDir = Vector3.right;
        }
        else
        {
            localGrabDir.Normalize();
        }

        isDragging = true;
    }

    public void OnInteractHold(HorrorPlayerController player, Vector2 mouseDelta)
    {
        if (!isDragging || isLocked) return;

        Transform cam = player.GetRayOrigin();
        if (cam == null) return;

        // Si el jugador s'allunya massa de la porta, la deixa anar
        if (Vector3.Distance(cam.position, doorPivot.position) > maxDragDistance)
        {
            player.ForceEndInteraction();
            return;
        }

        // Punt virtual on apunta la càmera a la distància original d'agafada
        Vector3 handWorldPos = cam.position + cam.forward * grabDistance;

        // Convertim el punt virtual a l'espai de la porta tancada per calcular l'angle exacte
        Quaternion closedWorldRot = doorPivot.parent != null
            ? doorPivot.parent.rotation * closedLocalRotation
            : closedLocalRotation;

        Vector3 handInClosedSpace = Quaternion.Inverse(closedWorldRot) * (handWorldPos - doorPivot.position);
        handInClosedSpace.y = 0f;

        // Evitem càlculs inestables si la mà virtual passa just pel centre de la frontissa
        if (handInClosedSpace.sqrMagnitude < 0.02f) return;

        float desiredAngle = Vector3.SignedAngle(localGrabDir, handInClosedSpace.normalized, Vector3.up);
        float angleDiff = Mathf.DeltaAngle(targetAngle, desiredAngle);

        // Evitem salts bruscos de 180° si el jugador gira l'esquena a la porta
        if (Mathf.Abs(angleDiff) < 120f)
        {
            targetAngle = Mathf.Clamp(targetAngle + angleDiff, minAngle, maxAngle);
        }
    }

    public void OnInteractEnd(HorrorPlayerController player)
    {
        isDragging = false;
    }
}