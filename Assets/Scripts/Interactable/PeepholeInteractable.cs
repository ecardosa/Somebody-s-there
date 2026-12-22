using UnityEngine;
using UnityEngine.Events;

public class PeepholeInteractable : MonoBehaviour, IInteractable
{
    [Header("Configuració del Forat")]
    public string peepholeId = "Peephole_01";
    public Transform peekViewPoint;

    [Tooltip("Si és true, mirar des de l'altra banda del forat girarà la vista 180° en direcció contrària.")]
    public bool allowBothSides = true;

    [Tooltip("Opcional: punt de vista manual per al costat contrari. Si es deixa buit, es calcula automàticament emmirallant Peek View Point.")]
    public Transform oppositePeekViewPoint;

    public float transitionSpeed = 7f;
    public bool allowLookAround = false;
    public float maxLookYaw = 25f;
    public float maxLookPitch = 15f;
    public bool requireEmptyHand = false;

    [Header("Events del Forat")]
    public UnityEvent onEnterPeephole;
    public UnityEvent onExitPeephole;

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null || player.IsPeeking) return false;
        if (requireEmptyHand && player.HasItemInHand) return false;
        return peekViewPoint != null;
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public void OnInteractStart(HorrorPlayerController player, RaycastHit hit)
    {
        if (CanInteract(player))
        {
            player.EnterPeephole(this);
        }
    }

    public void OnInteractHold(HorrorPlayerController player, Vector2 mouseDelta) { }
    public void OnInteractEnd(HorrorPlayerController player) { }

    /// <summary>
    /// Calcula la posició i rotació objectiu de la càmera segons de quin costat del forat entra el jugador.
    /// </summary>
    public void GetPeekPose(Vector3 viewerPosition, out Vector3 targetPos, out Quaternion targetRot)
    {
        if (allowBothSides && IsOnOppositeSide(viewerPosition))
        {
            if (oppositePeekViewPoint != null)
            {
                targetPos = oppositePeekViewPoint.position;
                targetRot = oppositePeekViewPoint.rotation;
                return;
            }

            Vector3 center = GetReferenceCenter();
            Vector3 forward = peekViewPoint.forward;
            float forwardOffset = Vector3.Dot(peekViewPoint.position - center, forward);

            // Emmiralla la posició a l'altra cara del forat i gira 180° al voltant de l'eix Y
            targetPos = peekViewPoint.position - forward * (2f * forwardOffset);
            targetRot = Quaternion.AngleAxis(180f, Vector3.up) * peekViewPoint.rotation;
            return;
        }

        targetPos = peekViewPoint.position;
        targetRot = peekViewPoint.rotation;
    }

    public bool IsOnOppositeSide(Vector3 viewerPosition)
    {
        if (peekViewPoint == null) return false;

        Vector3 toViewer = viewerPosition - GetReferenceCenter();
        return Vector3.Dot(toViewer, peekViewPoint.forward) > 0f;
    }

    private Vector3 GetReferenceCenter()
    {
        Collider col = GetComponentInChildren<Collider>();
        return col != null ? col.bounds.center : transform.position;
    }

    internal void TriggerEnterCallbacks() => onEnterPeephole?.Invoke();
    internal void TriggerExitCallbacks() => onExitPeephole?.Invoke();
}