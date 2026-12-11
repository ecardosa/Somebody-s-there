using UnityEngine;
using UnityEngine.Events;

public class DoorSwitch : MonoBehaviour, IInteractable
{
    [Header("Portes a Desbloquejar")]
    [Tooltip("Porta o portes que aquest interruptor desbloquejarà en activar-se.")]
    public DraggableDoor[] targetDoors;

    [Tooltip("Si és true, la porta reprodueix el seu so de desbloqueig (Unlock Sound Clip).")]
    public bool playDoorUnlockSound = true;

    [Header("Comportament de l'Interruptor")]
    [Tooltip("Si és true, un cop activat ja no es pot tornar a prémer. Si és false, fa de toggle (bloqueja/desbloqueja).")]
    public bool oneTimeUse = true;

    [Tooltip("Si és true, el jugador ha de tenir la mà dreta buida per accionar-lo.")]
    public bool requireEmptyHand = false;

    [Tooltip("Estat inicial (només lectura).")]
    [SerializeField] private bool isActivated = false;

    [Header("Animació Visual (Botó o Palanca)")]
    [Tooltip("Part mòbil que gira o s'enfonsa (p. ex. la maneta de la palanca o el botó). Opcional.")]
    public Transform movingPart;

    [Tooltip("Rotació local a sumar quan s'activa (ex: (45, 0, 0) per a una palanca).")]
    public Vector3 activeRotationOffset = Vector3.zero;

    [Tooltip("Desplaçament local a sumar quan s'activa (ex: (0, 0, -0.02) per a un botó que s'enfonsa).")]
    public Vector3 activePositionOffset = Vector3.zero;

    [Tooltip("Velocitat de transició de la palanca o el botó.")]
    public float animationSpeed = 10f;

    [Header("Llum Indicadora (Opcional)")]
    [Tooltip("Llum opcional que canvia de color en activar l'interruptor.")]
    public Light statusLight;
    public Color inactiveLightColor = Color.red;
    public Color activeLightColor = Color.green;

    [Header("Àudio de l'Interruptor")]
    [Tooltip("Si es deixa buit, es crea automàticament en 3D.")]
    public AudioSource switchAudioSource;
    public AudioClip activateSoundClip;
    public AudioClip deactivateSoundClip;
    [Range(0f, 1f)] public float soundVolume = 1f;

    [Header("Events Opcionals")]
    public UnityEvent onSwitchActivated;
    public UnityEvent onSwitchDeactivated;

    public bool IsActivated => isActivated;

    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;

    private void Awake()
    {
        if (movingPart != null)
        {
            initialLocalPos = movingPart.localPosition;
            initialLocalRot = movingPart.localRotation;
        }

        UpdateStatusLight();
    }

    private void Update()
    {
        if (movingPart == null) return;

        Vector3 targetPos = isActivated ? initialLocalPos + activePositionOffset : initialLocalPos;
        Quaternion targetRot = isActivated ? initialLocalRot * Quaternion.Euler(activeRotationOffset) : initialLocalRot;

        movingPart.localPosition = Vector3.Lerp(movingPart.localPosition, targetPos, Time.deltaTime * animationSpeed);
        movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation, targetRot, Time.deltaTime * animationSpeed);
    }

    // =========================================================================
    // IInteractable
    // =========================================================================

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null) return false;
        if (oneTimeUse && isActivated) return false;
        if (requireEmptyHand && player.HasItemInHand) return false;

        return true;
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(HorrorPlayerController player, RaycastHit hit)
    {
        if (!CanInteract(player)) return;

        ToggleSwitch();

        // Interacció d'un sol clic: alliberem l'estat d'arrossegament al jugador immediatament
        player.ForceEndInteraction();
    }

    public void OnInteractHold(HorrorPlayerController player, Vector2 mouseDelta) { }
    public void OnInteractEnd(HorrorPlayerController player) { }

    // =========================================================================
    // LÒGICA DE L'INTERRUPTOR
    // =========================================================================

    public void ToggleSwitch()
    {
        if (oneTimeUse && isActivated) return;

        isActivated = !isActivated;
        UpdateStatusLight();

        if (isActivated)
        {
            PlaySwitchSound(activateSoundClip);
            UnlockTargetDoors();
            onSwitchActivated?.Invoke();
        }
        else
        {
            PlaySwitchSound(deactivateSoundClip != null ? deactivateSoundClip : activateSoundClip);
            LockTargetDoors();
            onSwitchDeactivated?.Invoke();
        }
    }

    private void UnlockTargetDoors()
    {
        if (targetDoors == null) return;

        for (int i = 0; i < targetDoors.Length; i++)
        {
            if (targetDoors[i] != null)
            {
                targetDoors[i].UnlockDoor(playDoorUnlockSound);
            }
        }
    }

    private void LockTargetDoors()
    {
        if (targetDoors == null) return;

        for (int i = 0; i < targetDoors.Length; i++)
        {
            if (targetDoors[i] != null)
            {
                targetDoors[i].LockDoor();
            }
        }
    }

    private void UpdateStatusLight()
    {
        if (statusLight != null)
        {
            statusLight.color = isActivated ? activeLightColor : inactiveLightColor;
        }
    }

    private void PlaySwitchSound(AudioClip clip)
    {
        if (clip == null) return;

        if (switchAudioSource == null)
        {
            switchAudioSource = gameObject.AddComponent<AudioSource>();
            switchAudioSource.spatialBlend = 1f;
            switchAudioSource.playOnAwake = false;
        }

        switchAudioSource.PlayOneShot(clip, soundVolume);
    }
}