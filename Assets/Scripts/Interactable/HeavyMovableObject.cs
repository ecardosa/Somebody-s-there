using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class HeavyMovableObject : MonoBehaviour, IInteractable
{
    [Header("Propietats de Pes i Moviment")]
    [Tooltip("Multiplicador de la velocitat del jugador (0.4 = caixa de fusta, 0.25 = pedra molt pesada).")]
    [Range(0.15f, 0.8f)]
    public float moveSpeedMultiplier = 0.4f;

    [Tooltip("Inèrcia en arrencar i frenar (com més alt, més pesat se sent).")]
    [Range(0.1f, 0.6f)]
    public float movementInertia = 0.28f;

    [Tooltip("Massa física de l'objecte.")]
    public float objectMass = 150f;

    [Tooltip("Fregament quan ningú el mou (evita que rellisqui o que el jugador l'empenyi sense voler).")]
    public float idleLinearDamping = 10f;

    [Tooltip("Fregament mentre s'està arrossegant.")]
    public float movingLinearDamping = 2f;

    [Tooltip("Si és true, només es pot empènyer/estirar en línia recta segons la cara que hagis agafat.")]
    public bool lockToGrabAxis = false;

    [Header("Agafada i Restriccions")]
    [Tooltip("Distància màxima per posar-hi les dues mans.")]
    public float maxGrabDistance = 1.9f;

    [Tooltip("Si l'objecte s'encalla amb una paret i el jugador s'allunya més d'aquesta distància, el deixa anar.")]
    public float maxBreakDistance = 0.85f;

    [Tooltip("Si l'objecte cau per un desnivell més d'aquesta alçada, el jugador el deixa anar automàticament.")]
    public float maxVerticalBreak = 0.45f;

    [Tooltip("Si és true, el jugador ha d'estar dret per moure l'objecte.")]
    public bool requireStanding = true;

    [Header("Control de Càmera mentre el mous")]
    [Tooltip("Redueix la sensibilitat del ratolí per simular esforç.")]
    [Range(0.1f, 1f)]
    public float cameraSensitivityMultiplier = 0.35f;

    [Tooltip("Graus màxims que pots girar el cap cap als costats mentre aguantes l'objecte (0 = sense límit).")]
    public float maxLookYawOffset = 40f;

    public float minLookPitch = -45f;
    public float maxLookPitch = 45f;

    [Header("Àudio d'Arrossegament (Opcional)")]
    [Tooltip("AudioSource en Loop amb so de fusta o pedra fregant contra el terra.")]
    public AudioSource dragAudioSource;
    public float minSoundSpeed = 0.08f;
    [Range(0f, 1f)] public float maxSoundVolume = 0.8f;

    public Vector3 GrabAxisXZ { get; private set; }
    public bool IsBeingMoved => isBeingMoved;

    private Rigidbody rb;
    private Collider col;
    private HorrorPlayerController currentPlayer;

    private bool isBeingMoved = false;
    private Vector3 grabOffsetXZ;
    private float initialHeightDiff;

    private Vector3 commandVelocityXZ;
    private bool commandIsPulling = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        // Configuració física perquè mai s'aixequi del terra ni bolqui
        rb.mass = objectMass;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.linearDamping = idleLinearDamping;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;

        if (dragAudioSource != null)
        {
            dragAudioSource.loop = true;
            dragAudioSource.playOnAwake = false;
            dragAudioSource.volume = 0f;
        }
    }

    private void Update()
    {
        UpdateDragAudio();
    }

    private void FixedUpdate()
    {
        if (!isBeingMoved || currentPlayer == null) return;

        Vector3 playerPosXZ = new Vector3(currentPlayer.transform.position.x, 0f, currentPlayer.transform.position.z);
        Vector3 boxPosXZ = new Vector3(rb.position.x, 0f, rb.position.z);
        Vector3 expectedBoxXZ = playerPosXZ + grabOffsetXZ;

        float horizontalError = Vector3.Distance(boxPosXZ, expectedBoxXZ);
        float verticalError = Mathf.Abs((rb.position.y - currentPlayer.transform.position.y) - initialHeightDiff);

        // Si l'objecte s'encalla o cau per un esglaó/forat, el jugador el deixa anar
        if (horizontalError > maxBreakDistance || verticalError > maxVerticalBreak)
        {
            currentPlayer.ForceEndInteraction();
            return;
        }

        float maxMoveSpeed = currentPlayer.walkSpeed * moveSpeedMultiplier;
        Vector3 targetVelXZ;

        if (commandIsPulling)
        {
            // En estirar, l'objecte segueix el jugador mantenint la separació inicial
            Vector3 toExpected = expectedBoxXZ - boxPosXZ;
            targetVelXZ = Vector3.ClampMagnitude(toExpected / Time.fixedDeltaTime, maxMoveSpeed * 1.25f);
        }
        else
        {
            // En empènyer o desplaçar lateralment, l'objecte lidera i frena si el jugador queda bloquejat
            if (commandVelocityXZ.sqrMagnitude > 0.001f)
            {
                bool leadingTooFar = horizontalError > 0.25f && Vector3.Dot(commandVelocityXZ, boxPosXZ - expectedBoxXZ) > 0f;
                targetVelXZ = leadingTooFar ? Vector3.zero : commandVelocityXZ;
            }
            else
            {
                targetVelXZ = Vector3.zero;
            }
        }

        // Conservem sempre rb.linearVelocity.y perquè la gravetat mantingui l'objecte enganxat al terra
        rb.linearVelocity = new Vector3(targetVelXZ.x, rb.linearVelocity.y, targetVelXZ.z);
    }

    // =========================================================================
    // IInteractable
    // =========================================================================

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null || isBeingMoved) return false;
        if (player.HasItemInHand || player.IsPeeking || player.IsMovingHeavyObject) return false;
        if (requireStanding && player.IsCrouching) return false;

        // No permetem agafar l'objecte mentre està caient
        if (Mathf.Abs(rb.linearVelocity.y) > 0.5f) return false;

        Transform rayOrigin = player.GetRayOrigin();
        if (rayOrigin == null) return false;

        Vector3 closestPoint = col.ClosestPointOnBounds(rayOrigin.position);
        return Vector3.Distance(rayOrigin.position, closestPoint) <= maxGrabDistance;
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(HorrorPlayerController player, RaycastHit hit)
    {
        if (!CanInteract(player)) return;

        currentPlayer = player;
        isBeingMoved = true;

        grabOffsetXZ = new Vector3(
            rb.position.x - player.transform.position.x,
            0f,
            rb.position.z - player.transform.position.z
        );
        initialHeightDiff = rb.position.y - player.transform.position.y;

        // Calculem l'eix frontal d'empenta per si lockToGrabAxis està activat
        Vector3 flatNormal = new Vector3(-hit.normal.x, 0f, -hit.normal.z);
        if (flatNormal.sqrMagnitude > 0.1f)
        {
            GrabAxisXZ = flatNormal.normalized;
        }
        else
        {
            GrabAxisXZ = grabOffsetXZ.sqrMagnitude > 0.001f ? grabOffsetXZ.normalized : player.transform.forward;
        }

        commandVelocityXZ = Vector3.zero;
        commandIsPulling = false;
        rb.linearDamping = movingLinearDamping;

        player.StartMovingHeavyObject(this);
    }

    public void OnInteractHold(HorrorPlayerController player, Vector2 mouseDelta) { }

    public void OnInteractEnd(HorrorPlayerController player)
    {
        if (!isBeingMoved) return;

        isBeingMoved = false;
        commandVelocityXZ = Vector3.zero;
        commandIsPulling = false;

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        rb.linearDamping = idleLinearDamping;

        if (currentPlayer != null)
        {
            currentPlayer.StopMovingHeavyObject();
            currentPlayer = null;
        }
    }

    // =========================================================================
    // MÈTODES DE SINCRONITZACIÓ AMB EL JUGADOR I ÀUDIO
    // =========================================================================

    public void SetMovementCommand(Vector3 desiredVelXZ, bool isPulling)
    {
        commandVelocityXZ = desiredVelXZ;
        commandIsPulling = isPulling;
    }

    public Vector3 GetDesiredPlayerPositionXZ()
    {
        return new Vector3(transform.position.x - grabOffsetXZ.x, 0f, transform.position.z - grabOffsetXZ.z);
    }

    private void UpdateDragAudio()
    {
        if (dragAudioSource == null) return;

        float speed = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
        float maxSpeed = currentPlayer != null ? currentPlayer.walkSpeed * moveSpeedMultiplier : 1f;

        if (isBeingMoved && speed > minSoundSpeed)
        {
            if (!dragAudioSource.isPlaying) dragAudioSource.Play();
            float targetVol = Mathf.Clamp01(speed / Mathf.Max(0.1f, maxSpeed)) * maxSoundVolume;
            dragAudioSource.volume = Mathf.Lerp(dragAudioSource.volume, targetVol, Time.deltaTime * 10f);
        }
        else
        {
            dragAudioSource.volume = Mathf.Lerp(dragAudioSource.volume, 0f, Time.deltaTime * 12f);
            if (dragAudioSource.isPlaying && dragAudioSource.volume < 0.01f)
            {
                dragAudioSource.Stop();
            }
        }
    }
}