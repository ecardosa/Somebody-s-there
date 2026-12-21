using System.Collections;
using UnityEngine;

public class NovioController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Transform player;
    [SerializeField] private DialogueManager dialogueManager;

    [Header("Scene Points")]
    [SerializeField] private Transform outsideCarPoint;
    [SerializeField] private Transform fenceTargetPoint;
    [SerializeField] private Transform dodgeCarPoint;

    [Header("Dialogues")]
    [SerializeField] private string afterCarDialogueName = "novio_arribada_fora";

    [Header("Movement & Rotation Settings")]
    [SerializeField] private float walkSpeed = 1.3f;
    [SerializeField] private float rotationSpeed = 4f;
    [SerializeField] private float stoppingDistance = 0.1f;

    private bool lookAtPlayer = false;

    private void Update()
    {
        if (lookAtPlayer && player != null)
        {
            RotateTowards(player.position);
        }
    }

    // Es crida durant l'animació de sortida del cotxe (quan la càmera no el veu).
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

        // Comença a seguir el jugador amb la mirada.
        lookAtPlayer = true;
    }

    // Es crida just quan el jugador recupera el control a peu.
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
        // Deixa de girar cap al jugador i fa la ruta esquivant el cotxe fins a la tanca.
        lookAtPlayer = false;
        StartCoroutine(WalkPath(dodgeCarPoint, fenceTargetPoint));
    }

    // Mètode general per recórrer qualsevol seqüència de punts (1, 2, 3...) sense aturar-se als intermedis.
    public IEnumerator WalkPath(params Transform[] waypoints)
    {
        yield return WalkPath(true, waypoints);
    }

    public IEnumerator WalkPath(bool matchFinalRotation, params Transform[] waypoints)
    {
        if (waypoints == null || waypoints.Length == 0)
            yield break;

        // Busquem quin és l'últim punt vàlid (per si algun camp estigués buit).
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

            // Només s'atura i adopta la rotació final a l'últim punt del recorregut.
            yield return WalkToPoint(
                waypoints[i],
                stopAtEnd: isLastPoint,
                matchTargetRotation: isLastPoint && matchFinalRotation
            );
        }
    }

    // Mètode general per caminar des d'on sigui el personatge fins a qualsevol punt destí.
    public IEnumerator WalkToPoint(
        Transform target,
        bool stopAtEnd = true,
        bool matchTargetRotation = true)
    {
        if (target == null)
            yield break;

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

            // Gira suaument cap a la direcció on camina.
            RotateTowards(targetPos);

            // Avança ajustant l'alçada al terreny/carretera.
            Vector3 nextFlat = Vector3.MoveTowards(
                flatCurrent,
                flatTarget,
                walkSpeed * Time.deltaTime
            );

            float nextY = GetGroundHeight(nextFlat, currentPos.y);
            transform.position = new Vector3(nextFlat.x, nextY, nextFlat.z);

            yield return null;
        }

        // Si és un punt intermedi, acaba aquí i passa directe al següent sense tallar l'animació.
        if (!stopAtEnd)
            yield break;

        // Arriba al destí final: torna a Idle.
        if (animator != null)
        {
            animator.SetBool("IsWalking", false);
        }

        // Opcionalment, gira suaument fins a mirar cap on apunta la fletxa blava del punt destí.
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