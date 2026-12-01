using UnityEngine;

public interface IInteractable
{
    bool CanInteract(HorrorPlayerController player);
    void OnHoverEnter();
    void OnHoverExit();
    void OnInteractStart(HorrorPlayerController player, RaycastHit hit);
    void OnInteractHold(HorrorPlayerController player, Vector2 mouseDelta);
    void OnInteractEnd(HorrorPlayerController player);
}