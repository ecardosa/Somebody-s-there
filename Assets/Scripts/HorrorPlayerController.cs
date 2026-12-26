using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// First-person horror controller designed for heavy, deliberate movement,
/// conditional sprinting during chases, procedural head-bobbing, dynamo flashlight integration,
/// unified IInteractable system (pickups, doors, drawers, peepholes).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class HorrorPlayerController : MonoBehaviour
{
    public enum MovementState
    {
        Idle,
        Walking,
        Running,
        Crouching
    }

    [Header("Current State (Read-Only)")]
    [Tooltip("Tracks the player's current movement behavior.")]
    public MovementState currentState = MovementState.Idle;

    [Tooltip("ONLY allows the player to sprint when true (e.g., triggered by a monster chase manager).")]
    public bool estaPersecucio = false;

    [Header("Movement Speeds & Weight")]
    [Tooltip("Slow, deliberate base walking speed.")]
    public float walkSpeed = 2.4f;

    [Tooltip("Adrenaline sprint speed, accessible only when estaPersecucio is true.")]
    public float runSpeed = 5.0f;

    [Tooltip("Stealth speed when crouched.")]
    public float crouchSpeed = 1.2f;

    [Tooltip("Higher values make starting and stopping feel heavier and less arcade-y.")]
    [Range(0.05f, 0.5f)]
    public float movementSmoothTime = 0.18f;

    [Tooltip("Downward pull. Stronger gravity stops the player from feeling 'floaty' on steps.")]
    public float gravity = -19.62f;

    [Header("Mouse Look & Camera")]
    [Tooltip("Reference to the Transform that holds the main Camera.")]
    public Transform cameraPivot;

    [Tooltip("Base mouse sensitivity.")]
    public float mouseSensitivity = 1.8f;

    [Tooltip("Dampens mouse input so looking around feels weighty rather than twitchy.")]
    [Range(0.01f, 0.2f)]
    public float cameraSmoothTime = 0.06f;

    [Tooltip("Maximum upward look angle.")]
    public float maxLookUpAngle = 75f;

    [Tooltip("Maximum downward look angle.")]
    public float maxLookDownAngle = -80f;

    [Header("Crouch Settings")]
    [Tooltip("If true, pressing the crouch key toggles crouch. If false, player must hold the key.")]
    public bool toggleCrouch = true;

    public KeyCode crouchKey = KeyCode.LeftControl;
    public float standingHeight = 1.8f;
    public float crouchHeight = 1.0f;

    [Tooltip("Camera Y local position when standing.")]
    public float standingCameraY = 1.6f;

    [Tooltip("Camera Y local position when crouched.")]
    public float crouchingCameraY = 0.85f;

    [Tooltip("Speed at which the player lowers/raises into a crouch.")]
    public float crouchTransitionSpeed = 7f;

    [Tooltip("Layers detected above the player's head to prevent standing up inside vents/low ceilings.")]
    public LayerMask ceilingObstacleMask = ~0;

    [Header("Procedural Head Bob")]
    public bool enableHeadBob = true;

    [Tooltip("Subtle breathing sway when standing completely still.")]
    public float idleBobFrequency = 1.2f;
    public float idleBobAmplitude = 0.012f;

    [Tooltip("Slow, heavy footstep rhythm while walking.")]
    public float walkBobFrequency = 6.5f;
    public float walkBobAmplitude = 0.04f;

    [Tooltip("Frantic, heavy shaking while sprinting during a chase.")]
    public float runBobFrequency = 11.5f;
    public float runBobAmplitude = 0.075f;

    [Tooltip("Muted, careful steps while crouched.")]
    public float crouchBobFrequency = 4.5f;
    public float crouchBobAmplitude = 0.022f;

    [Header("Footsteps (Passes)")]
    public ControladorPasses controladorPasses;
    public float tempsPrimeraPassa = 0.3f;
    public float tempsPassaCaminant = 0.55f;
    public float tempsPassaCorrent = 0.35f;
    public float tempsPassaAjupit = 0.75f;
    private float temporitzadorPasses = 0f;

    [Header("Dynamo Flashlight Integration")]
    [Tooltip("Reference to the external DynamoFlashlight script.")]
    public DynamoFlashlight flashlight;

    [Tooltip("Key toggled to turn the flashlight on/off.")]
    public KeyCode toggleLightKey = KeyCode.F;

    [Tooltip("Key held down to crank and recharge the flashlight (only keyboard, no left click).")]
    public KeyCode rechargeKey = KeyCode.R;

    [Header("Unified Interaction (Left Click)")]
    [Tooltip("Camera used for casting the interaction ray. Defaults to Camera.main if left empty.")]
    public Camera playerCamera;

    [Tooltip("Empty Transform on the right side of the camera where picked-up items are held.")]
    public Transform rightHandHoldPoint;

    [Tooltip("Maximum distance from which the player can interact with objects, doors, drawers and holes.")]
    public float interactionDistance = 3.0f;

    [Tooltip("Layers that the interaction raycast can hit (exclude Player layer).")]
    public LayerMask interactionLayerMask = ~0;

    [Tooltip("Si és true, no es poden obrir portes ni calaixos amb un objecte a la mà. Desmarca per treure-ho.")]
    public bool blockDoorsAndDrawersWhenHoldingItem = true;

    [Tooltip("Tecla per deixar caure l'objecte que portes a la mà dreta (també serveix per sortir d'un forat).")]
    public KeyCode dropKey = KeyCode.E;

    [Tooltip("Permet deixar caure l'objecte o sortir d'un forat amb el clic esquerra.")]
    public bool allowLeftClickDrop = true;

    [Tooltip("Read-only reference to the currently held item.")]
    public PickupItem currentHeldItem;

    [Header("Peephole Settings")]
    [Tooltip("Amaga el model 3D de la llanterna i l'objecte de la mà mentre mires per un forat.")]
    public bool hideHandsWhilePeeking = true;

    [Header("Heavy Object Settings")]
    [Tooltip("Torna a encendre la llanterna en deixar anar l'objecte pesat si estava encesa abans.")]
    public bool restoreFlashlightAfterHeavyMove = true;

    [Header("Crosshair (Punt central rodó)")]
    public bool showCrosshair = true;
    public float crosshairSize = 5f;
    public float hoverCrosshairSize = 10f;
    public Color normalCrosshairColor = new Color(1f, 1f, 1f, 0.6f);
    public Color hoverCrosshairColor = new Color(1f, 0.85f, 0.2f, 0.95f);

    private Texture2D crosshairTexture;

    // --- Public Properties ---
    public bool IsCrouching => currentState == MovementState.Crouching;
    public bool HasItemInHand => currentHeldItem != null;
    public bool IsPeeking => activePeephole != null || isExitingPeephole;
    public bool IsMovingHeavyObject => activeHeavyObject != null;
    public bool IsReadingNote => activeNote != null;

    // --- Internal Private Variables ---
    private CharacterController controller;

    // Movement smoothing
    private Vector2 currentInputVector;
    private Vector2 smoothInputVelocity;
    private float verticalVelocity;

    // Camera look smoothing
    private float targetYaw;
    private float targetPitch;
    private float currentYaw;
    private float currentPitch;
    private float yawVelocity;
    private float pitchVelocity;

    // Crouch tracking
    private bool wantsToCrouch = false;
    private bool isCrouching = false;
    private float currentCameraBaseY;

    // Headbob tracking
    private float bobTimer = 0f;
    private Vector3 headBobOffset = Vector3.zero;

    // Unified Interaction tracking
    private IInteractable currentHoveredInteractable;
    private IInteractable activeInteractable;

    // Peephole tracking
    private PeepholeInteractable activePeephole;
    private bool isExitingPeephole = false;
    private float peekExitSpeed = 7f;
    private float peekYaw = 0f;
    private float peekPitch = 0f;
    private Vector3 originalCamLocalPos;
    private Quaternion originalCamLocalRot;
    private readonly List<Renderer> hiddenPeekRenderers = new List<Renderer>();
    private Vector3 exitStartLocalPos;
    private Quaternion exitStartLocalRot;
    private float exitProgress = 0f;
    private int ignoreMouseLookFrames = 0;
    private Vector3 activePeekTargetPos;
    private Quaternion activePeekTargetRot;

    // Note reading tracking
    private NoteInteractable activeNote;

    // Heavy object tracking
    private HeavyMovableObject activeHeavyObject;
    private Vector3 currentHeavyVelocity;
    private Vector3 heavySmoothVelocity;
    private float heavyBaseYaw;
    private bool wasFlashlightOnBeforeHeavy = false;
    private readonly List<Renderer> hiddenHeavyRenderers = new List<Renderer>();

    //Variable per saber si tenim llanterna o no
    public bool hasFlashlight = true;
    // Scripted Events / Cinematic control tracking
    private bool isControlLocked = false;
    private Transform cinematicLookTarget = null;
    private float cinematicLookSpeed = 5f;

    public bool IsControlLocked => isControlLocked;
    private bool isKeyAnimationPlaying = false;


    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (controladorPasses == null)
        {
            controladorPasses = GetComponent<ControladorPasses>();
        }

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (playerCamera != null)
        {
            originalCamLocalPos = playerCamera.transform.localPosition;
            originalCamLocalRot = playerCamera.transform.localRotation;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        controller.height = standingHeight;
        controller.center = new Vector3(0f, standingHeight * 0.5f, 0f);
        currentCameraBaseY = standingCameraY;

        targetYaw = currentYaw = transform.eulerAngles.y;
        if (cameraPivot != null)
        {
            targetPitch = currentPitch = cameraPivot.localEulerAngles.x;
        }
    }

    private void Update()
    {
        if (isControlLocked)
        {
            HandleCinematicControl();
            return;
        }

        if (IsPeeking)
        {
            HandlePeepholeUpdate();
            HandleDynamoInput();
            return;
        }

        if (IsReadingNote)
        {
            HandleNoteUpdate();
            return;
        }

        if (IsMovingHeavyObject)
        {
            HandleHeavyCameraLook();
            HandleHeavyMovement();
            HandleHeadBob();
            HandleFootsteps();
            HandleUnifiedInteraction();
            return;
        }

        HandleCameraLook();
        HandleCrouchState();
        HandleMovement();
        HandleHeadBob();
        HandleFootsteps();
        HandleUnifiedInteraction();
        HandleDynamoInput();
    }

    /// <summary>
    /// Bloqueja o desbloqueja el control del jugador durant un ScriptedEvent o cinemàtica.
    /// </summary>
    public void SetControlLocked(bool locked)
    {
        isControlLocked = locked;

        if (locked)
        {
            ForceEndInteraction();
            ClearHoveredInteractable();
            currentState = MovementState.Idle;
            currentInputVector = Vector2.zero;

            if (flashlight != null)
            {
                flashlight.inputRechargeHeld = false;
            }
        }
        else
        {
            cinematicLookTarget = null;
        }
    }

    /// <summary>
    /// Durant una cinemàtica, orienta suaument la càmera (i la llanterna) cap a un objectiu.
    /// Passa null per deixar de seguir-lo.
    /// </summary>
    public void SetCinematicLookTarget(Transform target, float lookSpeed = 5f)
    {
        cinematicLookTarget = target;
        cinematicLookSpeed = lookSpeed;
    }

    private void HandleCinematicControl()
    {
        if (cinematicLookTarget == null || cameraPivot == null) return;

        Vector3 toTarget = cinematicLookTarget.position - cameraPivot.position;
        if (toTarget.sqrMagnitude < 0.001f) return;

        Quaternion desiredRot = Quaternion.LookRotation(toTarget.normalized);
        Vector3 euler = desiredRot.eulerAngles;
        float desiredYaw = euler.y;
        float desiredPitch = euler.x > 180f ? euler.x - 360f : euler.x;
        desiredPitch = Mathf.Clamp(desiredPitch, maxLookDownAngle, maxLookUpAngle);

        currentYaw = Mathf.LerpAngle(currentYaw, desiredYaw, Time.deltaTime * cinematicLookSpeed);
        currentPitch = Mathf.LerpAngle(currentPitch, desiredPitch, Time.deltaTime * cinematicLookSpeed);

        // Sincronitzem els targets perquè no hi hagi cap salt brusc quan es retorni el control
        targetYaw = currentYaw;
        targetPitch = currentPitch;

        transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        cameraPivot.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
    }

    public Transform GetRayOrigin()
    {
        return playerCamera != null ? playerCamera.transform : cameraPivot;
    }

    // =========================================================================
    // CAMERA, CROUCH, MOVEMENT, HEADBOB & FOOTSEPS
    // =========================================================================

    private void HandleCameraLook()
    {
        if (cameraPivot == null) return;

        if (ignoreMouseLookFrames > 0)
        {
            ignoreMouseLookFrames--;
            return;
        }

        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
        // ... (la resta del mètode queda igual)

        targetYaw += mouseX;
        targetPitch -= mouseY;

        targetPitch = Mathf.Clamp(targetPitch, maxLookDownAngle, maxLookUpAngle);

        currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, cameraSmoothTime);
        currentPitch = Mathf.SmoothDamp(currentPitch, targetPitch, ref pitchVelocity, cameraSmoothTime);

        transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        cameraPivot.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
    }

    private void HandleCrouchState()
    {
        if (toggleCrouch)
        {
            if (Input.GetKeyDown(crouchKey))
            {
                wantsToCrouch = !wantsToCrouch;
            }
        }
        else
        {
            wantsToCrouch = Input.GetKey(crouchKey);
        }

        if (!wantsToCrouch && isCrouching)
        {
            if (!CanStandUp())
            {
                isCrouching = true;
            }
            else
            {
                isCrouching = false;
            }
        }
        else
        {
            isCrouching = wantsToCrouch;
        }

        float targetHeight = isCrouching ? crouchHeight : standingHeight;

        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);
        controller.center = new Vector3(0f, controller.height * 0.5f, 0f);

        float targetCamY = isCrouching ? crouchingCameraY : standingCameraY;
        currentCameraBaseY = Mathf.Lerp(currentCameraBaseY, targetCamY, Time.deltaTime * crouchTransitionSpeed);
    }

    private bool CanStandUp()
    {
        float radius = controller.radius * 0.9f;
        Vector3 origin = transform.position + Vector3.up * (crouchHeight - radius);
        float checkDistance = standingHeight - crouchHeight;

        return !Physics.SphereCast(origin, radius, Vector3.up, out _, checkDistance, ceilingObstacleMask, QueryTriggerInteraction.Ignore);
    }

    private void HandleMovement()
    {
        Vector2 rawInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (rawInput.sqrMagnitude > 1f)
        {
            rawInput.Normalize();
        }

        bool holdingSprint = Input.GetKey(KeyCode.LeftShift);
        bool isMovingForward = rawInput.y > 0.1f;
        bool canSprint = estaPersecucio && holdingSprint && !isCrouching && isMovingForward;

        float targetSpeed = walkSpeed;
        if (isCrouching)
        {
            currentState = MovementState.Crouching;
            targetSpeed = crouchSpeed;
        }
        else if (canSprint)
        {
            currentState = MovementState.Running;
            targetSpeed = runSpeed;
        }
        else if (rawInput.sqrMagnitude > 0.01f)
        {
            currentState = MovementState.Walking;
            targetSpeed = walkSpeed;
        }
        else
        {
            currentState = MovementState.Idle;
            targetSpeed = 0f;
        }

        Vector2 targetVelocity = rawInput * targetSpeed;
        currentInputVector = Vector2.SmoothDamp(currentInputVector, targetVelocity, ref smoothInputVelocity, movementSmoothTime);

        Vector3 moveDirection = (transform.right * currentInputVector.x) + (transform.forward * currentInputVector.y);

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2.5f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        moveDirection.y = verticalVelocity;

        controller.Move(moveDirection * Time.deltaTime);
    }

    private void HandleHeadBob()
    {
        if (cameraPivot == null) return;

        if (!enableHeadBob || !controller.isGrounded)
        {
            headBobOffset = Vector3.Lerp(headBobOffset, Vector3.zero, Time.deltaTime * 8f);
            cameraPivot.localPosition = new Vector3(0f, currentCameraBaseY, 0f) + headBobOffset;
            return;
        }

        float frequency = idleBobFrequency;
        float amplitude = idleBobAmplitude;

        float horizontalSpeed = new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;

        if (horizontalSpeed > 0.2f)
        {
            switch (currentState)
            {
                case MovementState.Crouching:
                    frequency = crouchBobFrequency;
                    amplitude = crouchBobAmplitude;
                    break;
                case MovementState.Running:
                    frequency = runBobFrequency;
                    amplitude = runBobAmplitude;
                    break;
                case MovementState.Walking:
                default:
                    frequency = walkBobFrequency;
                    amplitude = walkBobAmplitude;
                    break;
            }
        }

        bobTimer += Time.deltaTime * frequency;

        float bobY = Mathf.Sin(bobTimer) * amplitude;
        float bobX = Mathf.Cos(bobTimer * 0.5f) * (amplitude * 0.6f);

        Vector3 targetOffset = new Vector3(bobX, bobY, 0f);
        headBobOffset = Vector3.Lerp(headBobOffset, targetOffset, Time.deltaTime * 12f);

        cameraPivot.localPosition = new Vector3(0f, currentCameraBaseY, 0f) + headBobOffset;
    }

    private void HandleFootsteps()
    {
        if (controladorPasses == null || !controller.isGrounded) return;

        float horizontalSpeed = new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;

        if (horizontalSpeed < 0.2f || currentState == MovementState.Idle)
        {
            // Si encara queda temps d'espera d'una passa recent, el deixem baixar a poc a poc
            // però mai per sota de tempsPrimeraPassa (evita el doble so en parar i arrencar).
            if (temporitzadorPasses > tempsPrimeraPassa)
            {
                temporitzadorPasses = Mathf.Max(tempsPrimeraPassa, temporitzadorPasses - Time.deltaTime);
            }
            else
            {
                temporitzadorPasses = tempsPrimeraPassa;
            }
            return;
        }

        temporitzadorPasses -= Time.deltaTime;

        if (temporitzadorPasses <= 0f)
        {
            controladorPasses.ReproduirPassa();

            switch (currentState)
            {
                case MovementState.Running:
                    temporitzadorPasses = tempsPassaCorrent;
                    break;
                case MovementState.Crouching:
                    temporitzadorPasses = tempsPassaAjupit;
                    break;
                case MovementState.Walking:
                default:
                    temporitzadorPasses = tempsPassaCaminant;
                    break;
            }
        }
    }

    // =========================================================================
    // UNIFIED INTERACTION SYSTEM (LEFT CLICK)
    // =========================================================================

    private void HandleUnifiedInteraction()
    {
        if (isKeyAnimationPlaying) return;
        // 1. Si estem mantenint una interacció (porta, calaix o objecte pesat)
        if (activeInteractable != null)
        {
            if (Input.GetMouseButton(0))
            {
                Vector2 mouseDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
                activeInteractable.OnInteractHold(this, mouseDelta);
            }
            else
            {
                ForceEndInteraction();
            }
            return;
        }

        // 2. Detectar objecte interactuable sota la retícula
        RaycastHit hit;
        bool hasHit = UpdateHoveredInteractable(out hit);

        // 3. Clic Esquerre: prioritza interactuar (p. ex. obrir porta amb clau); si no apunta a res, deixa anar l'objecte
        if (Input.GetMouseButtonDown(0))
        {
            if (hasHit && currentHoveredInteractable != null)
            {
                IInteractable target = currentHoveredInteractable;
                ClearHoveredInteractable();

                activeInteractable = target;
                activeInteractable.OnInteractStart(this, hit);

                if (IsPeeking || IsReadingNote)
                {
                    activeInteractable = null;
                }
                return;
            }

            if (allowLeftClickDrop && currentHeldItem != null)
            {
                DropHeldItem();
                return;
            }
        }

        // 4. Tecla E: sempre deixa anar l'objecte que portes a la mà
        if (Input.GetKeyDown(dropKey) && currentHeldItem != null)
        {
            DropHeldItem();
        }
    }

    private bool UpdateHoveredInteractable(out RaycastHit validHit)
    {
        validHit = default;
        Transform rayOrigin = GetRayOrigin();
        if (rayOrigin == null)
        {
            ClearHoveredInteractable();
            return false;
        }

        if (Physics.Raycast(rayOrigin.position, rayOrigin.forward, out RaycastHit hit, interactionDistance, interactionLayerMask, QueryTriggerInteraction.Ignore))
        {
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(this))
            {
                if (currentHoveredInteractable != interactable)
                {
                    ClearHoveredInteractable();
                    currentHoveredInteractable = interactable;
                    currentHoveredInteractable.OnHoverEnter();
                }

                validHit = hit;
                return true;
            }
        }

        ClearHoveredInteractable();
        return false;
    }

    private void ClearHoveredInteractable()
    {
        if (currentHoveredInteractable != null)
        {
            currentHoveredInteractable.OnHoverExit();
            currentHoveredInteractable = null;
        }
    }

    public void ForceEndInteraction()
    {
        if (activeInteractable != null)
        {
            activeInteractable.OnInteractEnd(this);
            activeInteractable = null;
        }
    }

    // =========================================================================
    // PICKUP ITEMS & RAT INTEGRATION
    // =========================================================================

    public void EquipItem(PickupItem item)
    {
        if (item == null || rightHandHoldPoint == null || currentHeldItem != null) return;

        currentHeldItem = item;
        activeInteractable = null;
        currentHeldItem.OnPickup(rightHandHoldPoint);
        ScriptedEventManager.Instance?.NotifyItemPickedUp(currentHeldItem);
    }

    private void DropHeldItem()
    {
        if (currentHeldItem == null) return;

        Transform rayOrigin = GetRayOrigin();
        Vector3 dropDir = rayOrigin != null ? rayOrigin.forward : transform.forward;

        PickupItem dropped = currentHeldItem;
        currentHeldItem.OnDrop(dropDir);
        currentHeldItem = null;
        ScriptedEventManager.Instance?.NotifyItemDropped(dropped);
    }

    /// <summary>
    /// Elimina definitivament l'objecte que el jugador porta a la mà (p. ex. una clau d'un sol ús).
    /// </summary>
    public void ConsumeHeldItem()
    {
        if (currentHeldItem == null) return;

        PickupItem consumed = currentHeldItem;
        currentHeldItem = null;
        activeInteractable = null;

        consumed.transform.SetParent(null);
        Destroy(consumed.gameObject);
    }

    /// <summary>
    /// Cridat per una rata quan ataca el jugador i li roba l'objecte de la mà dreta.
    /// </summary>
    public PickupItem StealHeldItem()
    {
        if (currentHeldItem == null) return null;

        // Si estàvem mirant per un forat i l'objecte tenia els renderers amagats, els tornem a mostrar
        if (IsPeeking || IsReadingNote)
        {
            Renderer[] itemRenderers = currentHeldItem.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < itemRenderers.Length; i++)
            {
                itemRenderers[i].enabled = true;
                hiddenPeekRenderers.Remove(itemRenderers[i]);
            }
        }

        PickupItem stolenItem = currentHeldItem;
        currentHeldItem = null;
        stolenItem.transform.SetParent(null);
        ScriptedEventManager.Instance?.NotifyItemStolen(stolenItem);
        return stolenItem;
    }

    // =========================================================================
    // PEEPHOLE SYSTEM (MIRAR PER FORATS)
    // =========================================================================

    public void EnterPeephole(PeepholeInteractable peephole)
    {
        if (peephole == null || peephole.peekViewPoint == null || playerCamera == null) return;

        ForceEndInteraction();
        ClearHoveredInteractable();

        // Guardem la posició i rotació locals exactes d'aquest instant (evita el salt en sortir)
        originalCamLocalPos = playerCamera.transform.localPosition;
        originalCamLocalRot = playerCamera.transform.localRotation;

        SyncCameraAnglesFromTransform();
        currentInputVector = Vector2.zero;
        smoothInputVelocity = Vector2.zero;

        peephole.GetPeekPose(playerCamera.transform.position, out activePeekTargetPos, out activePeekTargetRot);

        activePeephole = peephole;
        isExitingPeephole = false;
        peekExitSpeed = peephole.transitionSpeed;
        peekYaw = 0f;
        peekPitch = 0f;
        currentState = MovementState.Idle;

        if (hideHandsWhilePeeking)
        {
            HideHandsForPeeking();
        }

        peephole.TriggerEnterCallbacks();
        ScriptedEventManager.Instance?.NotifyPeepholeEntered(peephole);
    }

    public void ExitPeephole()
    {
        if (activePeephole == null) return;

        PeepholeInteractable exitedHole = activePeephole;
        activePeephole = null;
        isExitingPeephole = true;

        exitStartLocalPos = playerCamera.transform.localPosition;
        exitStartLocalRot = playerCamera.transform.localRotation;
        exitProgress = 0f;

        exitedHole.TriggerExitCallbacks();
        ScriptedEventManager.Instance?.NotifyPeepholeExited(exitedHole);
    }

    private void HandlePeepholeUpdate()
    {
        if (playerCamera == null) return;

        if (activePeephole != null)
        {
            // Sortir del forat prement Clic Esquerre, E, Clic Dret o Escape
            bool exitPressed = Input.GetMouseButtonDown(0)
                || Input.GetKeyDown(dropKey)
                || Input.GetKeyDown(KeyCode.Escape)
                || Input.GetMouseButtonDown(1);

            if (exitPressed)
            {
                ExitPeephole();
                return;
            }

            Transform viewPoint = activePeephole.peekViewPoint;

            // Càmera completament fixa al punt de vista calculat (costat normal o contrari)
            playerCamera.transform.position = Vector3.Lerp(playerCamera.transform.position, activePeekTargetPos, Time.deltaTime * activePeephole.transitionSpeed);
            playerCamera.transform.rotation = Quaternion.Slerp(playerCamera.transform.rotation, activePeekTargetRot, Time.deltaTime * activePeephole.transitionSpeed);
        }
        else if (isExitingPeephole)
        {
            float duration = Mathf.Max(0.15f, 2.5f / Mathf.Max(0.1f, peekExitSpeed));
            exitProgress = Mathf.Clamp01(exitProgress + (Time.deltaTime / duration));
            float t = Mathf.SmoothStep(0f, 1f, exitProgress);

            playerCamera.transform.localPosition = Vector3.Lerp(exitStartLocalPos, originalCamLocalPos, t);
            playerCamera.transform.localRotation = Quaternion.Slerp(exitStartLocalRot, originalCamLocalRot, t);

            if (exitProgress >= 1f)
            {
                playerCamera.transform.localPosition = originalCamLocalPos;
                playerCamera.transform.localRotation = originalCamLocalRot;

                SyncCameraAnglesFromTransform();
                ignoreMouseLookFrames = 2;

                isExitingPeephole = false;
                RestoreHandsAfterPeeking();
            }
        }
    }

    private void SyncCameraAnglesFromTransform()
    {
        currentYaw = targetYaw = transform.eulerAngles.y;

        if (cameraPivot != null)
        {
            float rawPitch = cameraPivot.localEulerAngles.x;
            float normalizedPitch = rawPitch > 180f ? rawPitch - 360f : rawPitch;
            currentPitch = targetPitch = Mathf.Clamp(normalizedPitch, maxLookDownAngle, maxLookUpAngle);
        }

        yawVelocity = 0f;
        pitchVelocity = 0f;
    }

    private void HideHandsForPeeking()
    {
        hiddenPeekRenderers.Clear();

        if (flashlight != null)
        {
            HideRenderersInObject(flashlight.gameObject);
        }

        if (currentHeldItem != null)
        {
            HideRenderersInObject(currentHeldItem.gameObject);
        }
    }

    private void HideRenderersInObject(GameObject targetObj)
    {
        Renderer[] renderers = targetObj.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].enabled)
            {
                renderers[i].enabled = false;
                hiddenPeekRenderers.Add(renderers[i]);
            }
        }
    }

    private void RestoreHandsAfterPeeking()
    {
        for (int i = 0; i < hiddenPeekRenderers.Count; i++)
        {
            if (hiddenPeekRenderers[i] != null)
            {
                hiddenPeekRenderers[i].enabled = true;
            }
        }
        hiddenPeekRenderers.Clear();
    }

    // =========================================================================
    // NOTE SYSTEM (LLEGIR NOTES ESTIL RE / TLOU)
    // =========================================================================

    public void EnterNote(NoteInteractable note)
    {
        if (note == null || playerCamera == null || IsReadingNote) return;

        ForceEndInteraction();
        ClearHoveredInteractable();

        SyncCameraAnglesFromTransform();
        currentInputVector = Vector2.zero;
        smoothInputVelocity = Vector2.zero;
        currentState = MovementState.Idle;

        if (flashlight != null)
        {
            flashlight.inputRechargeHeld = false;
            flashlight.TurnOff();
        }

        // Amaga només les malles de les mans (el feix de llum de la llanterna continua encès il·luminant la nota!)
        if (hideHandsWhilePeeking)
        {
            HideHandsForPeeking();
        }

        activeNote = note;
        activeNote.BeginReading(playerCamera);
    }

    private void HandleNoteUpdate()
    {
        if (activeNote == null || playerCamera == null) return;

        if (activeNote.IsReading)
        {   
            /*
            // Permet encendre/apagar la llanterna amb F mentre llegeixes (estil The Last of Us)
            if (hasFlashlight && flashlight != null && Input.GetKeyDown(toggleLightKey))
            {
                flashlight.ToggleLightInput();
            }*/

            bool exitPressed = Input.GetKeyDown(dropKey)
                || Input.GetKeyDown(KeyCode.Escape)
                || Input.GetMouseButtonDown(1)
                || (!activeNote.allowRotation && Input.GetMouseButtonDown(0));

            if (exitPressed)
            {
                activeNote.BeginReturn();
                return;
            }

            activeNote.UpdateReading(playerCamera);
        }
        else if (activeNote.IsReturning)
        {
            bool finished = activeNote.UpdateReturn();
            if (finished)
            {
                activeNote = null;
                SyncCameraAnglesFromTransform();
                ignoreMouseLookFrames = 2;
                RestoreHandsAfterPeeking();
            }
        }
    }

    // =========================================================================
    // HEAVY MOVABLE OBJECTS (DUES MANS + AMAGAR LLANTERNA)
    // =========================================================================

    public void StartMovingHeavyObject(HeavyMovableObject heavyObj)
    {
        if (heavyObj == null) return;

        activeHeavyObject = heavyObj;
        heavyBaseYaw = targetYaw;
        currentHeavyVelocity = Vector3.zero;
        heavySmoothVelocity = Vector3.zero;
        currentInputVector = Vector2.zero;

        HideFlashlightForHeavyMove();
    }

    public void StopMovingHeavyObject()
    {
        if (activeHeavyObject == null) return;

        activeHeavyObject = null;
        currentHeavyVelocity = Vector3.zero;
        heavySmoothVelocity = Vector3.zero;

        RestoreFlashlightAfterHeavyMove();
    }

    private void HandleHeavyCameraLook()
    {
        if (cameraPivot == null || activeHeavyObject == null) return;

        float sens = mouseSensitivity * activeHeavyObject.cameraSensitivityMultiplier;
        float mouseX = Input.GetAxisRaw("Mouse X") * sens;
        float mouseY = Input.GetAxisRaw("Mouse Y") * sens;

        targetYaw += mouseX;
        targetPitch -= mouseY;

        if (activeHeavyObject.maxLookYawOffset > 0f)
        {
            targetYaw = Mathf.Clamp(
                targetYaw,
                heavyBaseYaw - activeHeavyObject.maxLookYawOffset,
                heavyBaseYaw + activeHeavyObject.maxLookYawOffset
            );
        }

        targetPitch = Mathf.Clamp(targetPitch, activeHeavyObject.minLookPitch, activeHeavyObject.maxLookPitch);

        currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, cameraSmoothTime);
        currentPitch = Mathf.SmoothDamp(currentPitch, targetPitch, ref pitchVelocity, cameraSmoothTime);

        transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        cameraPivot.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
    }

    private void HandleHeavyMovement()
    {
        if (activeHeavyObject == null) return;

        Vector2 rawInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (rawInput.sqrMagnitude > 1f) rawInput.Normalize();

        Vector3 desiredDir;
        if (activeHeavyObject.lockToGrabAxis)
        {
            desiredDir = activeHeavyObject.GrabAxisXZ * rawInput.y;
        }
        else
        {
            Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 flatRight = new Vector3(transform.right.x, 0f, transform.right.z).normalized;
            desiredDir = (flatRight * rawInput.x) + (flatForward * rawInput.y);
        }

        float targetSpeed = walkSpeed * activeHeavyObject.moveSpeedMultiplier;
        Vector3 targetVelXZ = desiredDir * targetSpeed;

        currentHeavyVelocity = Vector3.SmoothDamp(
            currentHeavyVelocity,
            targetVelXZ,
            ref heavySmoothVelocity,
            activeHeavyObject.movementInertia
        );

        Vector3 toBoxXZ = new Vector3(
            activeHeavyObject.transform.position.x - transform.position.x,
            0f,
            activeHeavyObject.transform.position.z - transform.position.z
        );

        bool isPulling = toBoxXZ.sqrMagnitude > 0.001f && Vector3.Dot(currentHeavyVelocity, toBoxXZ.normalized) < -0.1f;

        activeHeavyObject.SetMovementCommand(currentHeavyVelocity, isPulling);

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2.5f;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        if (isPulling)
        {
            Vector3 move = new Vector3(currentHeavyVelocity.x, verticalVelocity, currentHeavyVelocity.z);
            controller.Move(move * Time.deltaTime);
        }
        else
        {
            Vector3 desiredPlayerXZ = activeHeavyObject.GetDesiredPlayerPositionXZ();
            Vector3 currentPlayerXZ = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 correction = desiredPlayerXZ - currentPlayerXZ;
            Vector3 stepXZ = Vector3.ClampMagnitude(correction, (targetSpeed * 1.5f + 0.5f) * Time.deltaTime);

            controller.Move(new Vector3(stepXZ.x, verticalVelocity * Time.deltaTime, stepXZ.z));
        }

        float actualHorizontalSpeed = new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;
        currentState = actualHorizontalSpeed > 0.1f ? MovementState.Walking : MovementState.Idle;
    }

    private void HideFlashlightForHeavyMove()
    {
        hiddenHeavyRenderers.Clear();
        if (flashlight == null) return;

        wasFlashlightOnBeforeHeavy = hasFlashlight && flashlight.IsLightActive;
        flashlight.inputRechargeHeld = false;

        if (wasFlashlightOnBeforeHeavy)
        {
            flashlight.ForceSetLight(false);
        }

        Renderer[] renderers = flashlight.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].enabled)
            {
                renderers[i].enabled = false;
                hiddenHeavyRenderers.Add(renderers[i]);
            }
        }
    }

    private void RestoreFlashlightAfterHeavyMove()
    {
        for (int i = 0; i < hiddenHeavyRenderers.Count; i++)
        {
            if (hiddenHeavyRenderers[i] != null)
            {
                hiddenHeavyRenderers[i].enabled = true;
            }
        }
        hiddenHeavyRenderers.Clear();

        if (restoreFlashlightAfterHeavyMove && wasFlashlightOnBeforeHeavy && hasFlashlight && flashlight != null)
        {
            flashlight.ForceSetLight(true);
        }
        wasFlashlightOnBeforeHeavy = false;
    }

    // =========================================================================
    // DYNAMO FLASHLIGHT INPUT (NOMÉS TECLA R PER RECARREGAR)
    // =========================================================================

    private void HandleDynamoInput()
    {
        if (!hasFlashlight || flashlight == null) return;

        // Si mirem per un forat o tenim un objecte a la mà, no es pot recarregar la dinamo
        if (currentHeldItem != null || IsPeeking)
        {
            flashlight.inputRechargeHeld = false;

            if (Input.GetKeyDown(toggleLightKey))
            {
                flashlight.ToggleLightInput();
            }
            return;
        }

        // Recàrrega únicament amb la tecla R (clic esquerre reservat per interactuar)
        bool pressingRecharge = Input.GetKey(rechargeKey);
        flashlight.inputRechargeHeld = pressingRecharge;

        if (!flashlight.inputRechargeHeld && Input.GetKeyDown(toggleLightKey))
        {
            flashlight.ToggleLightInput();
        }
    }

    // =========================================================================
    // CROSSHAIR
    // =========================================================================

    private void OnGUI()
    {
        if (!showCrosshair || IsPeeking || IsReadingNote) return;

        if (crosshairTexture == null)
        {
            crosshairTexture = CreateCircleTexture(64);
        }

        bool isHovering = currentHoveredInteractable != null || activeInteractable != null;
        float size = isHovering ? hoverCrosshairSize : crosshairSize;
        GUI.color = isHovering ? hoverCrosshairColor : normalCrosshairColor;

        float centerX = (Screen.width - size) * 0.5f;
        float centerY = (Screen.height - size) * 0.5f;

        GUI.DrawTexture(new Rect(centerX, centerY, size, size), crosshairTexture);
        GUI.color = Color.white;
    }

    private Texture2D CreateCircleTexture(int resolution)
    {
        Texture2D tex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float center = (resolution - 1) * 0.5f;
        float radius = resolution * 0.5f - 1f;

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return tex;
    }

    // =========================================================================
    // RESETEJAR CONTROL DEL PLAYER AL SORTIR DEL COTXE
    // =========================================================================
    public void ResetPlayerControl()
    {
        ForceEndInteraction();
        targetYaw = currentYaw = transform.eulerAngles.y;
        targetPitch = currentPitch = 0f;

        yawVelocity = 0f;
        pitchVelocity = 0f;

        currentInputVector = Vector2.zero;
        smoothInputVelocity = Vector2.zero;
        verticalVelocity = 0f;

        wantsToCrouch = false;
        isCrouching = false;

        currentState = MovementState.Idle;

        currentCameraBaseY = standingCameraY;
        headBobOffset = Vector3.zero;
        bobTimer = 0f;

        controller.height = standingHeight;
        controller.center = new Vector3(
            0f, standingHeight * 0.5f, 0f
        );

        cameraPivot.localPosition = new Vector3(
            0f, standingCameraY, 0f
        );

        cameraPivot.localRotation = Quaternion.identity;
    }
    public void SetKeyAnimationPlaying(bool playing)
    {
        isKeyAnimationPlaying = playing;
    }

}   