using UnityEngine;
using UnityEngine.Events;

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

    [Header("Pany i Clau")]
    [Tooltip("Bloqueja la porta fins que s'obri amb la clau corresponent.")]
    public bool isLocked = false;

    [Tooltip("ID de la clau necessària (ha de coincidir amb el Key Id de KeyItem).")]
    public string requiredKeyId = "Clau_01";

    [Tooltip("AudioSource dedicat al so del pany (si es deixa buit, es crea automàticament en 3D a la porta).")]
    public AudioSource lockAudioSource;

    [Tooltip("So de pany obrint-se quan fas servir la clau correcta.")]
    public AudioClip unlockSoundClip;
    [Range(0f, 1f)] public float unlockSoundVolume = 1f;

    [Tooltip("So opcional quan cliques la porta tancada sense la clau correcta.")]
    public AudioClip lockedSoundClip;
    [Range(0f, 1f)] public float lockedSoundVolume = 0.8f;

    [Tooltip("Esdeveniment opcional en desbloquejar la porta (p. ex. per disparar un ScriptedEvent).")]
    public UnityEvent onDoorUnlocked;

    [Header("Àudio Opcional (Grinyol)")]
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

    /// <summary>
    /// Desbloqueja la porta externament (des d'un interruptor o un ScriptedEvent).
    /// </summary>
    public void UnlockDoor(bool playSound = true)
    {
        if (!isLocked) return;

        isLocked = false;

        if (playSound)
        {
            PlayLockSound(unlockSoundClip, unlockSoundVolume);
        }

        onDoorUnlocked?.Invoke();
    }

    /// <summary>
    /// Torna a bloquejar la porta externament (útil per a interruptors tipus toggle o esdeveniments).
    /// </summary>
    public void LockDoor()
    {
        isLocked = true;
    }

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null) return false;

        if (isLocked)
        {
            // Si portes una clau a la mà, sempre pots provar-la a la porta tancada
            if (player.currentHeldItem is KeyItem) return true;

            if (player.blockDoorsAndDrawersWhenHoldingItem && player.HasItemInHand) return false;

            // Amb la mà buida pots clicar-la per comprovar que està tancada
            return true;
        }

        if (player.blockDoorsAndDrawersWhenHoldingItem && player.HasItemInHand) return false;
        return true;
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(HorrorPlayerController player, RaycastHit hit)
    {
        if (!CanInteract(player)) return;

        if (isLocked)
        {
            TryUnlockWithPlayerKey(player);
            player.ForceEndInteraction();
            return;
        }

        Transform cam = player.GetRayOrigin();
        if (cam == null) return;

        grabDistance = Vector3.Distance(cam.position, hit.point);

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

        if (Vector3.Distance(cam.position, doorPivot.position) > maxDragDistance)
        {
            player.ForceEndInteraction();
            return;
        }

        Vector3 handWorldPos = cam.position + cam.forward * grabDistance;

        Quaternion closedWorldRot = doorPivot.parent != null
            ? doorPivot.parent.rotation * closedLocalRotation
            : closedLocalRotation;

        Vector3 handInClosedSpace = Quaternion.Inverse(closedWorldRot) * (handWorldPos - doorPivot.position);
        handInClosedSpace.y = 0f;

        if (handInClosedSpace.sqrMagnitude < 0.02f) return;

        float desiredAngle = Vector3.SignedAngle(localGrabDir, handInClosedSpace.normalized, Vector3.up);
        float angleDiff = Mathf.DeltaAngle(targetAngle, desiredAngle);

        if (Mathf.Abs(angleDiff) < 120f)
        {
            targetAngle = Mathf.Clamp(targetAngle + angleDiff, minAngle, maxAngle);
        }
    }

    public void OnInteractEnd(HorrorPlayerController player)
    {
        isDragging = false;
    }

    private void TryUnlockWithPlayerKey(HorrorPlayerController player)
    {
        KeyItem heldKey = player.currentHeldItem as KeyItem;

        bool keyMatches = heldKey != null &&
                          !string.IsNullOrWhiteSpace(requiredKeyId) &&
                          string.Equals(heldKey.keyId.Trim(), requiredKeyId.Trim(), System.StringComparison.OrdinalIgnoreCase);

        if (keyMatches)
        {
            isLocked = false;
            PlayLockSound(unlockSoundClip, unlockSoundVolume);

            if (heldKey.consumeOnUnlock)
            {
                player.ConsumeHeldItem();
            }

            onDoorUnlocked?.Invoke();
        }
        else
        {
            PlayLockSound(lockedSoundClip, lockedSoundVolume);
        }
    }

    private void PlayLockSound(AudioClip clip, float volume)
    {
        if (clip == null) return;

        if (lockAudioSource == null)
        {
            lockAudioSource = doorPivot.gameObject.AddComponent<AudioSource>();
            lockAudioSource.spatialBlend = 1f;
            lockAudioSource.playOnAwake = false;
        }

        lockAudioSource.PlayOneShot(clip, volume);
    }

    /// <summary>
    /// Desbloqueja i mou la porta fins a un angle concret des d'un ScriptedEvent.
    /// </summary>
    public void SetDoorAngleByScript(float angle, bool unlockDoor = true, bool playUnlockSound = false)
    {
        if (unlockDoor)
        {
            UnlockDoor(playUnlockSound);
        }

        targetAngle = Mathf.Clamp(angle, minAngle, maxAngle);
    }
}