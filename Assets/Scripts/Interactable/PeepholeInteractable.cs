using UnityEngine;

public class PeepholeInteractable : MonoBehaviour, IInteractable
{
    [Header("Configuració del Forat")]
    [Tooltip("Transform buit col·locat just al forat, amb la fletxa blava (Z) apuntant cap a on vols mirar.")]
    public Transform peekViewPoint;

    [Tooltip("Velocitat de transició de la càmera en entrar i sortir del forat.")]
    public float transitionSpeed = 7f;

    [Tooltip("Marge de rotació horitzontal permès dins del forat (graus).")]
    public float maxLookYaw = 25f;

    [Tooltip("Marge de rotació vertical permès dins del forat (graus).")]
    public float maxLookPitch = 15f;

    [Tooltip("Si és true, no es pot mirar pel forat mentre portes un objecte a la mà.")]
    public bool requireEmptyHand = false;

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
}