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

    [Header("Dialogues")]
    [SerializeField] private string afterCarDialogueName = "novio_arribada_fora";
    [SerializeField] private string fenceDialogueName = "novio_valla";

    [Header("Movement & Rotation Settings")]
    [SerializeField] private float walkSpeed = 1.3f;
    [SerializeField] private float rotationSpeed = 4f;
    [SerializeField] private float stoppingDistance = 0.1f;

    [Header("Events")]
    [SerializeField] private UnityEvent onReadyForFood;

    private bool lookAtPlayer = false;
    private Quaternion? desiredIdleRotation = null;

    private void Update()
    {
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

        // Un cop arriba a la valla mirant el paisatge, s'activa el diàleg de la valla.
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
                // "Els meus pares venien aquí de joves." -> Torna a idle.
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
        // Ens assegurem que quedi mirant el paisatge.
        lookAtPlayer = false;
        if (fenceTargetPoint != null)
        {
            desiredIdleRotation = fenceTargetPoint.rotation;
        }

        Debug.Log("Diàleg de la valla acabat. El jugador ja pot anar a buscar el menjar.");
        onReadyForFood?.Invoke();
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

            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                bestY = hit.point.y;
                found = true;
            }
        }

        return found ? bestY : fallbackY;
    }
}