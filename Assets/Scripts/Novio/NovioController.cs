using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class NovioController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform player;
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Scene Points")]
    [SerializeField] private Transform outsideCarPoint;
    [SerializeField] private Transform dodgeCarPoint;
    [SerializeField] private Transform fenceTargetPoint;
    [SerializeField] private Transform benchStandPoint;
    [SerializeField] private Transform benchSitPoint;
    [SerializeField] private Transform nightWindowPoint;
    [SerializeField] private Transform nightLeavePoint;

    [Header("Dialogues")]
    [SerializeField] private string afterCarDialogueName = "novio_arribada_fora";
    [SerializeField] private string fenceDialogueName = "novio_valla";
    [SerializeField] private string postStalkerDialogueName = "novio_post_stalker";
    [SerializeField] private string benchDialogueName = "novio_banc";
    [SerializeField] private string nightCarDialogueName = "novio_nit_cotxe";

    [Header("Movement & Rotation Settings")]
    [SerializeField] private float walkSpeed = 1.3f;
    [SerializeField] private float rotationSpeed = 4f;
    [SerializeField] private float stoppingDistance = 0.1f;

    [Header("Footsteps (Passes)")]
    [SerializeField] private ControladorPasses controladorPasses;
    [SerializeField] private float tempsPrimeraPassa = 0.25f;
    [SerializeField] private float tempsPassaCaminant = 0.55f;
    private float temporitzadorPasses = 0f;

    [Header("Bench Sit Settings")]
    [Tooltip("Segons aproximats que dura l'animació Look_Back_and_Sit abans de dir 'Vine va.' i desbloquejar el banc.")]
    [SerializeField] private float sitAnimationDuration = 2.0f;
    [Tooltip("Segons d'espera mentre gira el cap enrere abans de començar a baixar cap al seient.")]
    [SerializeField] private float sitMoveDelay = 0.45f;
    [Tooltip("Durada del desplaçament cap enrere fins a quedar assegut a benchSitPoint.")]
    [SerializeField] private float sitMoveDuration = 0.9f;

    [Header("Night Window Settings")]
    [Tooltip("Temps que triga a pujar des de la posició ajupida fins a tenir els peus a terra.")]
    [SerializeField] private float standUpFromWindowDuration = 0.5f;

    [Header("Events")]
    [SerializeField] private UnityEvent onReadyForFood;
    [SerializeField] private UnityEvent onNovioSeatedOnBench;
    [SerializeField] private UnityEvent onNovioLeftAtNight;
    [SerializeField] private UnityEvent onNightDialogueFinished; 

    [Tooltip("Objectes que el Novio ignorarà en calcular l'alçada del terra (ex: Banco).")]
    [SerializeField] private Transform[] ignoredGroundObjects;

    private bool lookAtPlayer = false;
    private Quaternion? desiredIdleRotation = null;

    private void Awake()
    {
        if (controladorPasses == null)
        {
            controladorPasses = GetComponent<ControladorPasses>();
        }

        temporitzadorPasses = tempsPrimeraPassa;
    }

    private void Update()
    {
        HandleFootsteps();

        if (lookAtPlayer && player != null)
        {
            RotateTowards(player.position);
        }
        else if (desiredIdleRotation.HasValue)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                desiredIdleRotation.Value,
                1f - Mathf.Exp(-rotationSpeed * Time.deltaTime)
            );

            if (Quaternion.Angle(transform.rotation, desiredIdleRotation.Value) <= 0.5f)
            {
                transform.rotation = desiredIdleRotation.Value;
                desiredIdleRotation = null;
            }
        }
    }

    private void HandleFootsteps()
    {
        if (controladorPasses == null || animator == null)
            return;

        bool isWalking = animator.GetBool("IsWalking");

        if (!isWalking)
        {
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
            temporitzadorPasses = tempsPassaCaminant;
        }
    }

    // Es crida durant l'animació de sortida del cotxe.
    public void TeleportOutsideCar()
    {
        if (outsideCarPoint == null)
            return;

        transform.SetParent(null, true);
        transform.position = outsideCarPoint.position;
        transform.rotation = outsideCarPoint.rotation;

        if (animator != null)
        {
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsListening", false);
            animator.SetTrigger("GoIdle");
        }

        desiredIdleRotation = null;
        lookAtPlayer = true;
    }

    // 1r diàleg fora del cotxe.
    public void StartAfterCarDialogue()
    {
        if (dialogueManager == null)
            return;

        dialogueManager.StartProximityDialogue(
            afterCarDialogueName,
            transform,
            OnAfterCarDialogueFinished
        );
    }

    private void OnAfterCarDialogueFinished()
    {
        lookAtPlayer = false;
        desiredIdleRotation = null;
        StartCoroutine(WalkToFenceAndStartDialogue());
    }

    private IEnumerator WalkToFenceAndStartDialogue()
    {
        yield return WalkPath(dodgeCarPoint, fenceTargetPoint);
        StartFenceDialogue();
    }

    // 2n diàleg a la valla.
    private void StartFenceDialogue()
    {
        if (dialogueManager == null)
            return;

        dialogueManager.StartProximityDialogue(
            fenceDialogueName,
            transform,
            OnFenceDialogueFinished,
            OnFenceDialogueLineShown
        );
    }

    private void OnFenceDialogueLineShown(string dialogueID)
    {
        switch (dialogueID)
        {
            case "novio_valla_4":
                // "És broma, haha." -> Tira emote mirant al player.
                if (animator != null)
                {
                    animator.SetTrigger("PlayEmote");
                }
                desiredIdleRotation = null;
                lookAtPlayer = true;
                break;

            case "novio_valla_5":
                // "Els meus pares venien aquí de joves." -> Torna a Idle mirant el paisatge.
                if (animator != null)
                {
                    animator.SetTrigger("GoIdle");
                }
                lookAtPlayer = false;
                if (fenceTargetPoint != null)
                {
                    desiredIdleRotation = fenceTargetPoint.rotation;
                }
                break;

            case "novio_valla_7":
                // "Sabies que diuen que sempre hi havia algú espiant-los des del túnel?" -> Mira al player.
                desiredIdleRotation = null;
                lookAtPlayer = true;
                break;

            case "novio_valla_8":
                // "Jo no m'ho crec, segur que ho diuen per espantar-me." -> Torna a mirar al paisatge.
                lookAtPlayer = false;
                if (fenceTargetPoint != null)
                {
                    desiredIdleRotation = fenceTargetPoint.rotation;
                }
                break;

            case "novio_valla_12":
                // "Tens raó." -> Es gira en Idle mirant la protagonista.
                desiredIdleRotation = null;
                lookAtPlayer = true;
                break;

            case "novio_valla_14":
                // "Sí, vaig a buscar-lo al cotxe." -> Torna a mirar el paisatge.
                lookAtPlayer = false;
                if (fenceTargetPoint != null)
                {
                    desiredIdleRotation = fenceTargetPoint.rotation;
                }
                break;
        }
    }

    private void OnFenceDialogueFinished()
    {
        lookAtPlayer = false;
        if (fenceTargetPoint != null)
        {
            desiredIdleRotation = fenceTargetPoint.rotation;
        }

        Debug.Log("Diàleg de la valla acabat. El jugador ja pot anar a buscar el menjar.");
        onReadyForFood?.Invoke();
    }

    // 3r diàleg a la valla (després d'agafar les galetes i veure l'stalker).
    // Connectar aquest mètode a CookiePickup -> On Cookies Picked Up.
    public void StartPostStalkerDialogue()
    {
        if (dialogueManager == null)
            return;

        dialogueManager.StartProximityDialogue(
            postStalkerDialogueName,
            transform,
            OnPostStalkerDialogueFinished,
            OnPostStalkerDialogueLineShown
        );
    }

    private void OnPostStalkerDialogueLineShown(string dialogueID)
    {
        switch (dialogueID)
        {
            case "novio_stalker_3":
                // "Hahaha, no diguis tonteries." -> Mira al player fent Listening_Gesture en loop.
                desiredIdleRotation = null;
                lookAtPlayer = true;
                if (animator != null)
                {
                    animator.SetBool("IsListening", true);
                }
                break;

            case "novio_stalker_5":
                // "Va en serio..." -> Para Listening_Gesture (torna a Idle) i torna a mirar el paisatge.
                if (animator != null)
                {
                    animator.SetBool("IsListening", false);
                }
                lookAtPlayer = false;
                if (fenceTargetPoint != null)
                {
                    desiredIdleRotation = fenceTargetPoint.rotation;
                }
                break;

            case "novio_stalker_7":
                // "Ho dius en serio?" -> Idle mirant a la novia.
                if (animator != null)
                {
                    animator.SetBool("IsListening", false);
                }
                desiredIdleRotation = null;
                lookAtPlayer = true;
                break;
        }
    }

    private void OnPostStalkerDialogueFinished()
    {
        if (animator != null)
        {
            animator.SetBool("IsListening", false);
        }

        lookAtPlayer = false;
        desiredIdleRotation = null;

        StartCoroutine(WalkToBenchAndSit());
    }

    private IEnumerator WalkToBenchAndSit()
    {
        // 1. Camina fins davant del banc (sense entrar a la fusta) i gira mirant el paisatge.
        Transform standPoint = benchStandPoint != null ? benchStandPoint : benchSitPoint;
        yield return WalkToPoint(standPoint, stopAtEnd: true, matchTargetRotation: true);

        // 2. Inicia Look_Back_and_Sit (després passa sol a Sit_and_Doze_Off).
        if (animator != null)
        {
            animator.ResetTrigger("GoIdle");
            animator.SetTrigger("SitBench");
        }

        // 3. Mentre flexiona els genolls per seure, el movem suaument cap enrere fins a benchSitPoint.
        if (benchSitPoint != null && standPoint != benchSitPoint)
        {
            if (sitMoveDelay > 0f)
            {
                yield return new WaitForSeconds(sitMoveDelay);
            }

            Vector3 startPos = transform.position;
            Vector3 endPos = benchSitPoint.position;
            float elapsed = 0f;

            while (elapsed < sitMoveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / sitMoveDuration));
                transform.position = Vector3.Lerp(startPos, endPos, t);
                yield return null;
            }

            transform.position = endPos;

            float remainingTime = sitAnimationDuration - sitMoveDelay - sitMoveDuration;
            if (remainingTime > 0f)
            {
                yield return new WaitForSeconds(remainingTime);
            }
        }
        else if (sitAnimationDuration > 0f)
        {
            yield return new WaitForSeconds(sitAnimationDuration);
        }

        // 4. Desbloquegem el banc i activem el diàleg "Vine va."
        onNovioSeatedOnBench?.Invoke();

        if (dialogueManager != null && !string.IsNullOrWhiteSpace(benchDialogueName))
        {
            dialogueManager.StartProximityDialogue(benchDialogueName, transform);
        }
    }

    // Es crida durant el fos a negre del banc.
    public void TeleportToNightWindow()
    {
        if (nightWindowPoint == null)
            return;

        StopAllCoroutines();
        lookAtPlayer = false;
        desiredIdleRotation = null;

        transform.position = nightWindowPoint.position;
        transform.rotation = nightWindowPoint.rotation;

        if (animator != null)
        {
            animator.SetBool("IsWalking", false);
            animator.SetBool("IsListening", false);
            animator.ResetTrigger("SitBench");
            animator.SetTrigger("GoIdle");
        }
    }

    // Es crida just quan acaba el FadeIn dins del cotxe.
    public void StartNightCarDialogue()
    {
        if (dialogueManager == null)
            return;

        dialogueManager.StartProximityDialogue(
            nightCarDialogueName,
            transform,
            OnNightCarDialogueFinished
        );
    }

    private void OnNightCarDialogueFinished()
    {
        onNightDialogueFinished?.Invoke();
        StartCoroutine(StandUpAndLeaveAtNight());
    }

    private IEnumerator StandUpAndLeaveAtNight()
    {
        // 1. S'aixeca suaument fins que els peus tornin a tocar a terra.
        Vector3 startPos = transform.position;
        float groundY = GetGroundHeight(startPos, startPos.y + 0.8f);
        Vector3 stoodUpPos = new Vector3(startPos.x, groundY, startPos.z);

        float elapsed = 0f;
        while (elapsed < standUpFromWindowDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / standUpFromWindowDuration));
            transform.position = Vector3.Lerp(startPos, stoodUpPos, t);
            yield return null;
        }

        transform.position = stoodUpPos;

        // 2. Marxa caminant cap a darrere el cotxe.
        if (nightLeavePoint != null)
        {
            yield return WalkToPoint(nightLeavePoint, stopAtEnd: true, matchTargetRotation: false);
        }

        // 3. Disparem l'event (per al crit del següent pas) i fem desaparèixer el Novio.
        onNovioLeftAtNight?.Invoke();
        gameObject.SetActive(false);
    }

    // Mètodes generals de moviment.
    public IEnumerator WalkPath(params Transform[] waypoints)
    {
        yield return WalkPath(true, waypoints);
    }

    public IEnumerator WalkPath(bool matchFinalRotation, params Transform[] waypoints)
    {
        if (waypoints == null || waypoints.Length == 0)
            yield break;

        int lastValidIndex = -1;
        for (int i = waypoints.Length - 1; i >= 0; i--)
        {
            if (waypoints[i] != null)
            {
                lastValidIndex = i;
                break;
            }
        }

        if (lastValidIndex == -1)
            yield break;

        for (int i = 0; i <= lastValidIndex; i++)
        {
            if (waypoints[i] == null)
                continue;

            bool isLastPoint = (i == lastValidIndex);

            yield return WalkToPoint(
                waypoints[i],
                stopAtEnd: isLastPoint,
                matchTargetRotation: isLastPoint && matchFinalRotation
            );
        }
    }

    public IEnumerator WalkToPoint(
        Transform target,
        bool stopAtEnd = true,
        bool matchTargetRotation = true)
    {
        if (target == null)
            yield break;

        lookAtPlayer = false;
        desiredIdleRotation = null;

        if (animator != null)
        {
            animator.SetBool("IsWalking", true);
        }

        while (true)
        {
            Vector3 currentPos = transform.position;
            Vector3 targetPos = target.position;

            Vector3 flatCurrent = new Vector3(currentPos.x, 0f, currentPos.z);
            Vector3 flatTarget = new Vector3(targetPos.x, 0f, targetPos.z);

            if (Vector3.Distance(flatCurrent, flatTarget) <= stoppingDistance)
                break;

            RotateTowards(targetPos);

            Vector3 nextFlat = Vector3.MoveTowards(
                flatCurrent,
                flatTarget,
                walkSpeed * Time.deltaTime
            );

            float nextY = GetGroundHeight(nextFlat, currentPos.y);
            transform.position = new Vector3(nextFlat.x, nextY, nextFlat.z);

            yield return null;
        }

        if (!stopAtEnd)
            yield break;

        if (animator != null)
        {
            animator.SetBool("IsWalking", false);
        }

        if (matchTargetRotation)
        {
            while (Quaternion.Angle(transform.rotation, target.rotation) > 1f)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    target.rotation,
                    1f - Mathf.Exp(-rotationSpeed * Time.deltaTime)
                );

                yield return null;
            }

            transform.rotation = target.rotation;
        }
    }

    private void RotateTowards(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            1f - Mathf.Exp(-rotationSpeed * Time.deltaTime)
        );
    }

    private float GetGroundHeight(Vector3 xzPos, float fallbackY)
    {
        Vector3 rayOrigin = new Vector3(xzPos.x, fallbackY + 1.0f, xzPos.z);

        RaycastHit[] hits = Physics.RaycastAll(
            rayOrigin,
            Vector3.down,
            3.0f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        float closestDist = float.MaxValue;
        float bestY = fallbackY;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            if (IsIgnoredGroundObject(hit.transform))
                continue;

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                bestY = hit.point.y;
                found = true;
            }
        }

        return found ? bestY : fallbackY;
    }

    private bool IsIgnoredGroundObject(Transform hitTransform)
    {
        if (ignoredGroundObjects == null)
            return false;

        foreach (Transform ignored in ignoredGroundObjects)
        {
            if (ignored != null && (hitTransform == ignored || hitTransform.IsChildOf(ignored)))
                return true;
        }

        return false;
    }
}