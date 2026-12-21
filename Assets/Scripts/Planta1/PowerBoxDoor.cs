
using UnityEngine;

public class PowerBoxDoor : MonoBehaviour, IInteractable
{
    [Header("References")]
    [SerializeField] private Transform doorBone;

    [Header("Door Settings")]
    [SerializeField] private Vector3 closedEuler = new Vector3(-260f, -90f, 0f);
    [SerializeField] private Vector3 openEuler = new Vector3(-139f, -90f, 0f);
    [SerializeField] private float smoothTime = 0.08f;
    [SerializeField] private float maxDragDistance = 3.5f;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource creakAudioSource;
    [SerializeField] private float minSoundSpeed = 2f;
    [SerializeField] private float maxSoundSpeed = 90f;
    [SerializeField] private float maxSoundVolume = 0.2f;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    private Vector3 rotationAxis;
    private float maxAngle;

    private float currentAngle;
    private float targetAngle;
    private float angleVelocity;

    private Vector3 localGrabDir;
    private float grabDistance;
    private bool isDragging;

    private void Awake()
    {
        closedRotation = Quaternion.Euler(closedEuler);
        openRotation = Quaternion.Euler(openEuler);

        Quaternion difference =
            Quaternion.Inverse(closedRotation) * openRotation;

        difference.ToAngleAxis(out maxAngle, out rotationAxis);

        if (maxAngle > 180f)
        {
            maxAngle = 360f - maxAngle;
            rotationAxis = -rotationAxis;
        }

        doorBone.localRotation = closedRotation;
    }

    private void Update()
    {
        currentAngle = Mathf.SmoothDamp(
            currentAngle, targetAngle, ref angleVelocity, smoothTime
        );

        doorBone.localRotation = Quaternion.Slerp(
            closedRotation, openRotation,
            maxAngle > 0.001f ? currentAngle / maxAngle : 0f
        );

        UpdateDoorAudio();
    }

    private void UpdateDoorAudio()
    {
        if (creakAudioSource == null) return;

        float speed = Mathf.Abs(angleVelocity);

        float targetVolume = speed > minSoundSpeed
            ? Mathf.InverseLerp(minSoundSpeed, maxSoundSpeed, speed)
                * maxSoundVolume
            : 0f;

        creakAudioSource.volume = Mathf.MoveTowards(
            creakAudioSource.volume,
            targetVolume,
            Time.deltaTime * 2f
        );

        if (speed > minSoundSpeed && !creakAudioSource.isPlaying)
        {
            creakAudioSource.Play();
        }
        else if (speed <= minSoundSpeed &&
                 creakAudioSource.volume <= 0.001f &&
                 creakAudioSource.isPlaying)
        {
            creakAudioSource.Stop();
        }
    }

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null || doorBone == null) return false;

        if (player.blockDoorsAndDrawersWhenHoldingItem &&
            player.HasItemInHand) return false;

        return true;
    }

    public void OnInteractStart(
        HorrorPlayerController player, RaycastHit hit)
    {
        if (!CanInteract(player)) return;

        Transform cam = player.GetRayOrigin();

        if (cam == null) return;

        grabDistance = Vector3.Distance(
            cam.position, hit.point
        );

        Vector3 worldOffset = hit.point - doorBone.position;

        localGrabDir =
            Quaternion.Inverse(doorBone.rotation) * worldOffset;

        localGrabDir = Vector3.ProjectOnPlane(
            localGrabDir, rotationAxis
        );

        if (localGrabDir.sqrMagnitude < 0.000001f) return;

        localGrabDir.Normalize();

        isDragging = true;
    }

    public void OnInteractHold(
        HorrorPlayerController player, Vector2 mouseDelta)
    {
        if (!isDragging) return;

        Transform cam = player.GetRayOrigin();

        if (cam == null) return;

        if (Vector3.Distance(cam.position, doorBone.position)
            > maxDragDistance)
        {
            player.ForceEndInteraction();
            return;
        }

        Vector3 handWorldPos =
            cam.position + cam.forward * grabDistance;

        Quaternion closedWorldRot = doorBone.parent != null
            ? doorBone.parent.rotation * closedRotation
            : closedRotation;

        Vector3 handInClosedSpace =
            Quaternion.Inverse(closedWorldRot) *
            (handWorldPos - doorBone.position);

        handInClosedSpace = Vector3.ProjectOnPlane(
            handInClosedSpace, rotationAxis
        );

        if (handInClosedSpace.sqrMagnitude < 0.000001f) return;

        float desiredAngle = Vector3.SignedAngle(
            localGrabDir,
            handInClosedSpace.normalized,
            rotationAxis
        );

        float angleDiff = Mathf.DeltaAngle(
            targetAngle, desiredAngle
        );

        if (Mathf.Abs(angleDiff) < 120f)
        {
            targetAngle = Mathf.Clamp(
                targetAngle + angleDiff,
                0f,
                maxAngle
            );
        }
    }

    public void OnInteractEnd(HorrorPlayerController player)
    {
        isDragging = false;
        targetAngle = currentAngle;
        angleVelocity = 0f;
    }

    public void OnHoverEnter() { }

    public void OnHoverExit() { }
}
