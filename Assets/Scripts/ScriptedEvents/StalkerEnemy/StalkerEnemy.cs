using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class StalkerEnemy : MonoBehaviour
{
    [Header("Referències")]
    [Tooltip("Objecte fill que conté el model 3D de l'enemic (ENEMICTPOSE). Es mantindrà amagat fins que aparegui.")]
    public GameObject visualRoot;

    [Tooltip("Si es deixa buit, buscarà automàticament el HorrorPlayerController de l'escena.")]
    public HorrorPlayerController player;

    [Header("Animacions")]
    [Tooltip("Animator del model 3D (ENEMICTPOSE). Si es deixa buit, es busca automàticament als fills.")]
    public Animator enemyAnimator;

    [Tooltip("Nom del paràmetre Bool a l'Animator per a l'estat de treure el cap (Peek).")]
    public string animPeekBool = "IsPeeking";

    [Tooltip("Nom del paràmetre Trigger opcional en ser descobert (deixa-ho buit si no el fas servir).")]
    public string animSpottedTrigger = "";

    [Tooltip("Nom del paràmetre Bool a l'Animator per a l'estat de fugida (Running).")]
    public string animFleeBool = "IsRunning";

    [Tooltip("Temps d'espera opcional després d'activar IsRunning abans de moure's cap al FleePoint.")]
    public float fleeMoveDelay = 0f;

    [Header("Detecció de Mirada del Jugador")]
    [Tooltip("Angle del con al voltant del punt central de la pantalla per considerar que el mires.")]
    [Range(2f, 35f)]
    public float sightConeAngle = 12f;

    [Tooltip("Distància màxima des de la qual el jugador el pot detectar amb la mirada.")]
    public float maxSightDistance = 30f;

    [Tooltip("Segons que el jugador l'ha de mirar seguits abans que reaccioni.")]
    public float lookDurationToTrigger = 0.12f;

    [Tooltip("Posició local del cap respecte al pivot de l'enemic (amb el pivot als peus, ajusta la Y a l'alçada del cap del model).")]
    public Vector3 headLocalOffset = new Vector3(0f, 1.7f, 0f);

    [Tooltip("Si el jugador s'acosta per sota d'aquesta distància sense mirar-lo, l'enemic fuig igualment (0 = desactivat).")]
    public float proximityForceFleeDistance = 3.5f;

    [Header("Fugida i Moviment")]
    [Tooltip("Pausa breu de contacte visual quan el descobreixes abans de sortir corrent.")]
    public float reactionFreezeTime = 0.15f;

    [Tooltip("Velocitat amb què corre cap al FleePoint.")]
    public float fleeSpeed = 7.5f;

    [Tooltip("Velocitat de gir cap al FleePoint.")]
    public float fleeTurnSpeed = 12f;

    [Tooltip("Deixa-ho a 0 quan facis servir un model 3D amb animació de córrer (només era pel bot del 'bean').")]
    public float fleeBobAmplitude = 0f;
    public float fleeBobFrequency = 16f;

    [Header("Àudio Tètric")]
    [Tooltip("So tètric / ensurt en 2D que sona quan el jugador el descobreix i fuig.")]
    public AudioClip scareSoundClip;
    [Range(0f, 1f)] public float scareSoundVolume = 0.9f;

    [Tooltip("So 3D subtil opcional en aparèixer.")]
    public AudioClip appearSoundClip;
    [Range(0f, 1f)] public float appearSoundVolume = 0.5f;

    [Tooltip("So 3D opcional mentre corre cap al FleePoint (passes / fulles).")]
    public AudioClip fleeSoundClip;
    [Range(0f, 1f)] public float fleeSoundVolume = 0.75f;

    [Header("Events Globals")]
    public UnityEvent onEnemyAppeared;
    public UnityEvent onEnemySpotted;
    public UnityEvent onEnemyVanished;

    public bool IsActiveInWorld { get; private set; }

    private AudioSource fleeAudioSource;
    private Coroutine activeRoutine;

    private void Awake()
    {
        if (enemyAnimator == null)
        {
            enemyAnimator = GetComponentInChildren<Animator>(true);
        }

        SetEnemyVisible(false);
    }

    private void Start()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<HorrorPlayerController>();
        }
    }

    // =========================================================================
    // MÈTODES PÚBLICS PER CRIDAR DES DE SCRIPTED EVENT (INSPECTOR)
    // =========================================================================

    public void TriggerAppearance(StalkerSpot spot)
    {
        if (spot == null)
        {
            Debug.LogWarning("StalkerEnemy: S'ha cridat TriggerAppearance amb un StalkerSpot buit (null).");
            return;
        }

        if (player == null)
        {
            player = FindFirstObjectByType<HorrorPlayerController>();
            if (player == null)
            {
                Debug.LogWarning("StalkerEnemy: No s'ha trobat cap HorrorPlayerController a l'escena.");
                return;
            }
        }

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            StopFleeAudio();
        }

        activeRoutine = StartCoroutine(AppearanceRoutine(spot));
    }

    public void ForceVanish()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        StopFleeAudio();
        SetAnimatorBool(animPeekBool, false);
        SetAnimatorBool(animFleeBool, false);
        SetEnemyVisible(false);
    }

    // =========================================================================
    // SEQÜÈNCIA D'APARICIÓ, DETECCIÓ I FUGIDA
    // =========================================================================

    private IEnumerator AppearanceRoutine(StalkerSpot spot)
    {
        Transform sp = spot.EffectiveSpawn;
        Vector3 hiddenPos = sp.position;
        Quaternion hiddenRot = sp.rotation;

        float sideDir = spot.peekSide == StalkerSpot.PeekSide.Dreta ? 1f : -1f;
        Vector3 peekPos = hiddenPos + sp.right * (spot.peekSideOffset * sideDir);
        Quaternion peekRot = hiddenRot * Quaternion.Euler(0f, 0f, -spot.peekLeanAngle * sideDir);

        transform.SetPositionAndRotation(hiddenPos, hiddenRot);
        SetEnemyVisible(true);
        ResetAnimatorOnAppear(spot.useCornerPeek);

        if (appearSoundClip != null)
        {
            AudioSource.PlayClipAtPoint(appearSoundClip, hiddenPos, appearSoundVolume);
        }

        onEnemyAppeared?.Invoke();
        spot.onSpotAppeared?.Invoke();

        // 1. Entrada (amb o sense tret de cap)
        if (spot.useCornerPeek)
        {
            SetAnimatorBool(animPeekBool, true);

            if (spot.animatePeekIn && spot.peekInDuration > 0f)
            {
                yield return LerpTransformRoutine(transform, hiddenPos, hiddenRot, peekPos, peekRot, spot.peekInDuration);
            }
            else
            {
                transform.SetPositionAndRotation(peekPos, peekRot);
            }
        }

        // 2. Esperar que el jugador el miri (o s'acosti massa / s'esgoti el temps)
        float lookTimer = 0f;
        float waitTimer = 0f;
        bool wasSpotted = false;

        while (!wasSpotted)
        {
            waitTimer += Time.deltaTime;

            if (!spot.useCornerPeek && spot.facePlayerWhileWaiting)
            {
                FaceTargetHorizontal(transform, player.transform.position, 4f);
            }

            if (IsPlayerLookingAtMe(spot.requireFlashlightOn))
            {
                lookTimer += Time.deltaTime;
                if (lookTimer >= lookDurationToTrigger)
                {
                    wasSpotted = true;
                }
            }
            else
            {
                lookTimer = Mathf.Max(0f, lookTimer - Time.deltaTime * 2f);
            }

            if (proximityForceFleeDistance > 0f)
            {
                if (Vector3.Distance(player.transform.position, transform.position) <= proximityForceFleeDistance)
                {
                    wasSpotted = true;
                }
            }

            if (spot.maxWaitDuration > 0f && waitTimer >= spot.maxWaitDuration)
            {
                break;
            }

            yield return null;
        }

        // 3. Ensurt i pausa breu de contacte visual
        if (wasSpotted)
        {
            Play2DScareSound();
            SetAnimatorTrigger(animSpottedTrigger);
            onEnemySpotted?.Invoke();
            spot.onSpotSpotted?.Invoke();

            if (reactionFreezeTime > 0f)
            {
                yield return new WaitForSeconds(reactionFreezeTime);
            }
        }

        // 4. Amagar el cap darrere la cantonada abans de córrer
        if (spot.useCornerPeek)
        {
            SetAnimatorBool(animPeekBool, false);

            if (spot.retractBeforeFleeing && spot.retractDuration > 0f)
            {
                yield return LerpTransformRoutine(transform, transform.position, transform.rotation, hiddenPos, hiddenRot, spot.retractDuration);
            }
        }

        // 5. Córrer cap al FleePoint del spot
        if (spot.fleePoint != null)
        {
            SetAnimatorBool(animFleeBool, true);

            if (fleeMoveDelay > 0f)
            {
                yield return new WaitForSeconds(fleeMoveDelay);
            }

            StartFleeAudio();

            Vector3 basePos = transform.position;
            float bobTimer = 0f;

            while (Vector3.Distance(basePos, spot.fleePoint.position) > 0.15f)
            {
                Vector3 moveDir = spot.fleePoint.position - basePos;
                basePos = Vector3.MoveTowards(basePos, spot.fleePoint.position, fleeSpeed * Time.deltaTime);

                float bobY = 0f;
                if (fleeBobAmplitude > 0f)
                {
                    bobTimer += Time.deltaTime * fleeBobFrequency;
                    bobY = Mathf.Abs(Mathf.Sin(bobTimer)) * fleeBobAmplitude;
                }

                transform.position = basePos + Vector3.up * bobY;

                Vector3 flatDir = new Vector3(moveDir.x, 0f, moveDir.z);
                if (flatDir.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * fleeTurnSpeed);
                }

                yield return null;
            }

            StopFleeAudio();
            SetAnimatorBool(animFleeBool, false);
        }

        // 6. Desaparèixer
        SetAnimatorBool(animPeekBool, false);
        SetAnimatorBool(animFleeBool, false);
        SetEnemyVisible(false);
        activeRoutine = null;
        onEnemyVanished?.Invoke();
        spot.onSpotVanished?.Invoke();
    }

    // =========================================================================
    // DETECCIÓ DE MIRADA I AUXILIARS
    // =========================================================================

    private bool IsPlayerLookingAtMe(bool requireFlashlight)
    {
        Transform cam = player.GetRayOrigin();
        if (cam == null) return false;

        Vector3 headWorldPos = transform.TransformPoint(headLocalOffset);
        Vector3 toHead = headWorldPos - cam.position;
        float distance = toHead.magnitude;

        if (distance > maxSightDistance) return false;

        float angle = Vector3.Angle(cam.forward, toHead.normalized);
        if (angle > sightConeAngle) return false;

        if (requireFlashlight)
        {
            if (!player.hasFlashlight || player.flashlight == null || !player.flashlight.IsLightActive)
            {
                return false;
            }

            Light spotLight = player.flashlight.spotlight;
            if (spotLight != null)
            {
                Vector3 toHeadFromLight = headWorldPos - spotLight.transform.position;
                if (toHeadFromLight.magnitude > spotLight.range) return false;
                if (Vector3.Angle(spotLight.transform.forward, toHeadFromLight.normalized) > spotLight.spotAngle * 0.5f) return false;
            }
        }

        RaycastHit[] hits = Physics.RaycastAll(cam.position, toHead.normalized, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitT = hits[i].transform;
            if (hitT.IsChildOf(player.transform)) continue;
            if (hitT.IsChildOf(transform)) continue;

            return false;
        }

        return true;
    }

    private void SetEnemyVisible(bool visible)
    {
        IsActiveInWorld = visible;

        if (visualRoot != null && visualRoot != gameObject)
        {
            visualRoot.SetActive(visible);
        }
        else
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = visible;

            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = visible;
        }
    }

    private IEnumerator LerpTransformRoutine(Transform target, Vector3 startPos, Quaternion startRot, Vector3 endPos, Quaternion endRot, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            target.SetPositionAndRotation(Vector3.Lerp(startPos, endPos, t), Quaternion.Slerp(startRot, endRot, t));
            yield return null;
        }
        target.SetPositionAndRotation(endPos, endRot);
    }

    private void FaceTargetHorizontal(Transform target, Vector3 lookAtPos, float speed)
    {
        Vector3 dir = lookAtPos - target.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion rot = Quaternion.LookRotation(dir.normalized);
            target.rotation = Quaternion.Slerp(target.rotation, rot, Time.deltaTime * speed);
        }
    }

    private void Play2DScareSound()
    {
        if (scareSoundClip == null) return;

        GameObject tempAudio = new GameObject("TempStalkerScare2D");
        AudioSource src = tempAudio.AddComponent<AudioSource>();
        src.clip = scareSoundClip;
        src.volume = scareSoundVolume;
        src.spatialBlend = 0f;
        src.Play();
        Destroy(tempAudio, scareSoundClip.length + 0.1f);
    }

    private void StartFleeAudio()
    {
        if (fleeSoundClip == null) return;

        if (fleeAudioSource == null)
        {
            fleeAudioSource = GetComponent<AudioSource>();
            if (fleeAudioSource == null) fleeAudioSource = gameObject.AddComponent<AudioSource>();
        }

        fleeAudioSource.clip = fleeSoundClip;
        fleeAudioSource.volume = fleeSoundVolume;
        fleeAudioSource.spatialBlend = 1f;
        fleeAudioSource.loop = true;
        fleeAudioSource.Play();
    }

    private void StopFleeAudio()
    {
        if (fleeAudioSource != null && fleeAudioSource.isPlaying)
        {
            fleeAudioSource.Stop();
        }
    }

    private void ResetAnimatorOnAppear(bool startsPeeking)
    {
        if (enemyAnimator == null || !enemyAnimator.isActiveAndEnabled) return;

        enemyAnimator.Rebind();
        enemyAnimator.Update(0f);
        SetAnimatorBool(animPeekBool, startsPeeking);
        SetAnimatorBool(animFleeBool, false);
    }

    private void SetAnimatorBool(string paramName, bool value)
    {
        if (enemyAnimator != null && enemyAnimator.isActiveAndEnabled && !string.IsNullOrWhiteSpace(paramName))
        {
            enemyAnimator.SetBool(paramName, value);
        }
    }

    private void SetAnimatorTrigger(string paramName)
    {
        if (enemyAnimator != null && enemyAnimator.isActiveAndEnabled && !string.IsNullOrWhiteSpace(paramName))
        {
            enemyAnimator.SetTrigger(paramName);
        }
    }
}