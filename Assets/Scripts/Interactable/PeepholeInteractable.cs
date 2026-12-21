using UnityEngine;
using UnityEngine.Events;

public class PeepholeInteractable : MonoBehaviour, IInteractable
{
    [Header("Configuració del Forat")]
    public string peepholeId = "Peephole_01";
    public Transform peekViewPoint;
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

    internal void TriggerEnterCallbacks() => onEnterPeephole?.Invoke();
    internal void TriggerExitCallbacks() => onExitPeephole?.Invoke();
}