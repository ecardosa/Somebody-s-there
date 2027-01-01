using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

[RequireComponent(typeof(Collider))]
public class NoteInteractable : MonoBehaviour, IInteractable
{
    private enum NoteState
    {
        Idle,
        Reading,
        Returning
    }

    [Header("Identificació i Contingut")]
    public string noteId = "Nota_01";

    [Tooltip("Text net opcional (estil Resident Evil) per mostrar a la part inferior mentre llegeixes.")]
    [TextArea(3, 8)]
    public string transcriptionText = "";

    [Tooltip("Si és true, el text transcrit es mostra automàticament en obrir la nota (es pot amagar/mostrar amb T).")]
    public bool showTranscriptionByDefault = false;

    [Header("Posició de Lectura davant la Càmera")]
    [Tooltip("Distància a la qual se situa el paper respecte a la càmera (0.30 - 0.40 evita que travessi parets).")]
    public float readDistance = 0.34f;

    [Tooltip("Ajust fi X/Y davant la càmera (ex: Y = 0.02 per pujar-la una mica sobre els subtítols).")]
    public Vector2 readPositionOffset = new Vector2(0f, 0.015f);

    [Tooltip("Rotació extra per encarar el model cap a la càmera. Per un Quad de Unity: (0,0,0). Per un Plane de Unity: (-90,0,0).")]
    public Vector3 readRotationOffset = Vector3.zero;

    [Tooltip("Velocitat amb què la nota vola cap a la càmera en obrir-la.")]
    public float openTransitionSpeed = 10f;

    [Tooltip("Durada en segons del retorn de la nota al seu lloc original.")]
    public float returnDuration = 0.28f;

    [Header("Inspecció (Rotació i Zoom)")]
    [Tooltip("Permet rotar la nota arrossegant amb el clic esquerre (estil Resident Evil).")]
    public bool allowRotation = true;

    [Tooltip("Si és true, pots girar el paper 360° per llegir-ne el darrere. Si és false, només s'inclina lleugerament.")]
    public bool allowFullFlip = false;

    public float maxTiltAngle = 35f;
    public float rotationSensitivity = 3.5f;

    [Tooltip("Permet acostar/allunyar la nota amb la roda del ratolí.")]
    public bool allowZoom = true;
    public float maxZoomIn = 0.12f;
    public float maxZoomOut = 0.12f;

    [Header("Interacció i Il·luminació")]
    [Tooltip("Si és true, el jugador ha de tenir la mà dreta buida per llegir la nota.")]
    public bool requireEmptyHand = false;

    [Tooltip("Llum molt suau temporal perquè la nota es pugui llegir fins i tot amb la llanterna apagada (0 = desactivada).")]
    [Range(0f, 1.5f)]
    public float readingFillLightIntensity = 0.25f;

    [Header("Outline (Contorn en apuntar)")]
    public bool enableOutline = true;
    public Color outlineColor = new Color(1f, 0.85f, 0.2f, 1f);
    [Range(0.01f, 0.15f)]
    public float outlineScale = 0.04f;

    [Header("Àudio de Paper")]
    public AudioSource noteAudioSource;
    public AudioClip pickupPaperSound;
    public AudioClip putDownPaperSound;
    [Range(0f, 1f)] public float paperSoundVolume = 0.8f;

    [Header("UI de Controls i Transcripció")]
    public bool showControlsHint = true;
    public KeyCode toggleTranscriptionKey = KeyCode.T;

    [Header("Events Opcionals")]
    public UnityEvent onFirstTimeRead;
    public UnityEvent onNoteOpened;
    public UnityEvent onNoteClosed;

    public bool IsReading => state == NoteState.Reading;
    public bool IsReturning => state == NoteState.Returning;
    public bool HasBeenRead => hasBeenRead;

    private NoteState state = NoteState.Idle;
    private bool hasBeenRead = false;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Transform originalParent;

    private Vector3 returnStartPos;
    private Quaternion returnStartRot;
    private float returnProgress = 0f;

    private float currentYawOffset = 0f;
    private float currentPitchOffset = 0f;
    private float currentZoomOffset = 0f;
    private bool isShowingTranscription = false;

    private Collider[] cachedColliders;
    private Rigidbody cachedRb;
    private bool originalKinematicState;
    private GameObject outlineObject;
    private Light readingLight;

    // Estils OnGUI
    private GUIStyle transcriptionBoxStyle;
    private GUIStyle hintStyle;
    private Texture2D darkBgTexture;

    private void Awake()
    {
        cachedColliders = GetComponentsInChildren<Collider>(true);
        cachedRb = GetComponent<Rigidbody>();

        if (enableOutline)
        {
            CreateOutlineObject();
        }
    }

    private void OnDestroy()
    {
        if (readingLight != null)
        {
            Destroy(readingLight.gameObject);
        }

        if (darkBgTexture != null)
        {
            Destroy(darkBgTexture);
        }
    }

    // =========================================================================
    // IInteractable
    // =========================================================================

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null || state != NoteState.Idle) return false;
        if (player.IsReadingNote || player.IsPeeking) return false;
        if (requireEmptyHand && player.HasItemInHand) return false;

        return true;
    }

    public void OnHoverEnter()
    {
        SetHighlight(true);
    }

    public void OnHoverExit()
    {
        SetHighlight(false);
    }

    public void OnInteractStart(HorrorPlayerController player, RaycastHit hit)
    {
        if (CanInteract(player))
        {
            player.EnterNote(this);
        }
    }

    public void OnInteractHold(HorrorPlayerController player, Vector2 mouseDelta) { }
    public void OnInteractEnd(HorrorPlayerController player) { }

    // =========================================================================
    // FLUX DE LECTURA I RETORN (CRIDAT PER HorrorPlayerController)
    // =========================================================================

    public void BeginReading(Camera cam)
    {
        if (cam == null) return;

        SetHighlight(false);

        originalPosition = transform.position;
        originalRotation = transform.rotation;
        originalParent = transform.parent;

        transform.SetParent(null, true);

        SetCollidersEnabled(false);
        if (cachedRb != null)
        {
            originalKinematicState = cachedRb.isKinematic;
            cachedRb.isKinematic = true;
        }

        currentYawOffset = 0f;
        currentPitchOffset = 0f;
        currentZoomOffset = 0f;
        isShowingTranscription = showTranscriptionByDefault && !string.IsNullOrWhiteSpace(transcriptionText);

        state = NoteState.Reading;

        UpdateReadingLight(cam, true);
        PlayPaperSound(pickupPaperSound);

        if (!hasBeenRead)
        {
            hasBeenRead = true;
            onFirstTimeRead?.Invoke();
        }

        onNoteOpened?.Invoke();
    }

    public void UpdateReading(Camera cam)
    {
        if (state != NoteState.Reading || cam == null) return;

        if (!string.IsNullOrWhiteSpace(transcriptionText) && Input.GetKeyDown(toggleTranscriptionKey))
        {
            isShowingTranscription = !isShowingTranscription;
        }

        if (allowRotation && Input.GetMouseButton(0))
        {
            float mouseX = Input.GetAxisRaw("Mouse X") * rotationSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * rotationSensitivity;

            currentYawOffset += mouseX;
            currentPitchOffset += mouseY;

            if (!allowFullFlip)
            {
                currentYawOffset = Mathf.Clamp(currentYawOffset, -maxTiltAngle, maxTiltAngle);
                currentPitchOffset = Mathf.Clamp(currentPitchOffset, -maxTiltAngle, maxTiltAngle);
            }
            else
            {
                currentPitchOffset = Mathf.Clamp(currentPitchOffset, -75f, 75f);
            }
        }

        if (allowZoom)
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                currentZoomOffset = Mathf.Clamp(currentZoomOffset - scroll * 0.025f, -maxZoomIn, maxZoomOut);
            }
        }

        Transform camT = cam.transform;
        float finalDist = Mathf.Max(0.12f, readDistance + currentZoomOffset);

        Vector3 targetPos = camT.position
            + camT.forward * finalDist
            + camT.right * readPositionOffset.x
            + camT.up * readPositionOffset.y;

        Quaternion inspectRot = Quaternion.AngleAxis(-currentYawOffset, camT.up)
                              * Quaternion.AngleAxis(currentPitchOffset, camT.right);

        Quaternion baseFacingRot = Quaternion.LookRotation(camT.forward, camT.up) * Quaternion.Euler(readRotationOffset);
        Quaternion targetRot = inspectRot * baseFacingRot;

        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * openTransitionSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * openTransitionSpeed);

        UpdateReadingLight(cam, true);
    }

    public void BeginReturn()
    {
        if (state != NoteState.Reading) return;

        state = NoteState.Returning;
        returnStartPos = transform.position;
        returnStartRot = transform.rotation;
        returnProgress = 0f;

        UpdateReadingLight(null, false);
        PlayPaperSound(putDownPaperSound != null ? putDownPaperSound : pickupPaperSound);
    }

    /// <summary>
    /// Retorna true quan la nota ja ha tornat exactament al seu lloc original.
    /// </summary>
    public bool UpdateReturn()
    {
        if (state != NoteState.Returning) return true;

        float dur = Mathf.Max(0.05f, returnDuration);
        returnProgress = Mathf.Clamp01(returnProgress + (Time.deltaTime / dur));
        float t = Mathf.SmoothStep(0f, 1f, returnProgress);

        transform.position = Vector3.Lerp(returnStartPos, originalPosition, t);
        transform.rotation = Quaternion.Slerp(returnStartRot, originalRotation, t);

        if (returnProgress >= 1f)
        {
            transform.SetParent(originalParent, true);
            transform.SetPositionAndRotation(originalPosition, originalRotation);

            if (cachedRb != null)
            {
                cachedRb.isKinematic = originalKinematicState;
            }

            SetCollidersEnabled(true);
            state = NoteState.Idle;
            onNoteClosed?.Invoke();
            return true;
        }

        return false;
    }

    // =========================================================================
    // UI MINIMALISTA (TRANSCRIPCIÓ + CONTROLS)
    // =========================================================================

    private void OnGUI()
    {
        if (state != NoteState.Reading) return;

        EnsureGUIStyles();

        float marginBottom = 26f;

        if (showControlsHint)
        {
            string hint = allowRotation ? "[Clic Esq. + Ratolí] Rotar   |   " : "";
            if (!string.IsNullOrWhiteSpace(transcriptionText))
            {
                hint += $"[{toggleTranscriptionKey}] Text   |   ";
            }
            hint += "[E / Esc / Clic Dret] Deixar";

            Rect hintRect = new Rect(0f, Screen.height - marginBottom - 26f, Screen.width, 26f);
            GUI.Label(hintRect, hint, hintStyle);
        }

        if (isShowingTranscription && !string.IsNullOrWhiteSpace(transcriptionText))
        {
            float boxWidth = Mathf.Min(Screen.width * 0.72f, 760f);
            GUIContent content = new GUIContent(transcriptionText);
            float boxHeight = transcriptionBoxStyle.CalcHeight(content, boxWidth - 36f) + 26f;
            float maxHeight = Screen.height * 0.36f;
            boxHeight = Mathf.Min(boxHeight, maxHeight);

            float x = (Screen.width - boxWidth) * 0.5f;
            float y = Screen.height - marginBottom - 36f - boxHeight;

            GUI.Box(new Rect(x, y, boxWidth, boxHeight), content, transcriptionBoxStyle);
        }
    }

    private void EnsureGUIStyles()
    {
        if (darkBgTexture == null)
        {
            darkBgTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            darkBgTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.72f));
            darkBgTexture.Apply();
        }

        if (transcriptionBoxStyle == null)
        {
            transcriptionBoxStyle = new GUIStyle(GUI.skin.box)
            {
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                padding = new RectOffset(18, 18, 12, 12)
            };
            transcriptionBoxStyle.normal.textColor = new Color(0.95f, 0.94f, 0.9f, 1f);
            transcriptionBoxStyle.normal.background = darkBgTexture;
        }

        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14
            };
            hintStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f, 0.85f);
        }
    }

    // =========================================================================
    // AUXILIARS (OUTLINE, LLUM SUAVITZADA, ÀUDIO)
    // =========================================================================

    private void CreateOutlineObject()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mf == null || mr == null) return;

        outlineObject = new GameObject("Outline");
        outlineObject.transform.SetParent(transform, false);
        outlineObject.transform.localPosition = Vector3.zero;
        outlineObject.transform.localRotation = Quaternion.identity;
        outlineObject.transform.localScale = Vector3.one * (1f + outlineScale);

        MeshFilter outlineMf = outlineObject.AddComponent<MeshFilter>();
        outlineMf.sharedMesh = mf.sharedMesh;

        MeshRenderer outlineMr = outlineObject.AddComponent<MeshRenderer>();
        outlineMr.shadowCastingMode = ShadowCastingMode.Off;

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");

        Material outlineMat = new Material(unlitShader);
        outlineMat.SetColor("_BaseColor", outlineColor);
        outlineMat.color = outlineColor;
        outlineMat.SetInt("_Cull", (int)CullMode.Front);

        outlineMr.material = outlineMat;
        outlineObject.SetActive(false);
    }

    private void SetHighlight(bool highlight)
    {
        if (outlineObject != null)
        {
            outlineObject.SetActive(highlight && state == NoteState.Idle);
        }
    }

    private void SetCollidersEnabled(bool enabledState)
    {
        if (cachedColliders == null) return;
        for (int i = 0; i < cachedColliders.Length; i++)
        {
            if (cachedColliders[i] != null) cachedColliders[i].enabled = enabledState;
        }
    }

    private void UpdateReadingLight(Camera cam, bool active)
    {
        if (readingFillLightIntensity <= 0f)
        {
            if (readingLight != null) readingLight.enabled = false;
            return;
        }

        if (active && cam != null)
        {
            if (readingLight == null)
            {
                GameObject lightObj = new GameObject("TempNoteReadingLight");
                readingLight = lightObj.AddComponent<Light>();
                readingLight.type = LightType.Point;
                readingLight.range = 1.2f;
                readingLight.color = new Color(1f, 0.96f, 0.88f);
                readingLight.shadows = LightShadows.None;
            }

            readingLight.intensity = readingFillLightIntensity;
            readingLight.transform.position = cam.transform.position + cam.transform.forward * 0.12f;
            readingLight.enabled = true;
        }
        else if (readingLight != null)
        {
            readingLight.enabled = false;
        }
    }

    private void PlayPaperSound(AudioClip clip)
    {
        if (clip == null) return;

        if (noteAudioSource == null)
        {
            noteAudioSource = GetComponent<AudioSource>();
            if (noteAudioSource == null)
            {
                noteAudioSource = gameObject.AddComponent<AudioSource>();
                noteAudioSource.spatialBlend = 0.3f;
                noteAudioSource.playOnAwake = false;
            }
        }

        noteAudioSource.PlayOneShot(clip, paperSoundVolume);
    }
}