using System;
using System.Collections;
using UnityEngine;

public class DoorController : MonoBehaviour, IInteractable
{
    public enum HingeSide
    {
        Right,
        Left
    }

    public enum OpeningDirection
    {
        Inward,
        Outward
    }

    [Header("References")]
    [SerializeField] private Transform doorRoot;
    [SerializeField] private Transform doorHandle;

    [Header("Door Settings")]
    [SerializeField] private HingeSide hingeSide = HingeSide.Right;
    [SerializeField] private OpeningDirection openingDirection;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float openDuration = 0.8f;
    [SerializeField] private bool startsOpen = false;
    [SerializeField] private bool locked = false;

    [Header("Key Settings")]
    [SerializeField] private string requiredKeyId = "";

    [Header("Handle Animation")]
    [SerializeField] private float handleAngle = 30f;
    [SerializeField] private float handlePressDuration = 0.15f;
    [SerializeField] private float handleReleaseDuration = 0.2f;

    [Header("Locked Door Animation")]
    [SerializeField] private int lockedAttempts = 2;
    [SerializeField] private float lockedPressDuration = 0.08f;
    [SerializeField] private float lockedReleaseDuration = 0.1f;
    [SerializeField] private float lockedAttemptInterval = 0.05f;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource doorAudioSource;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;
    [SerializeField] private AudioClip lockedSound;

    [SerializeField] private AudioClip unlockSound;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    private Quaternion handleRestRotation;
    private Quaternion handlePressedRotation;

    private bool isOpen;
    private bool isAnimating;

    private void Awake()
    {
        ApplyHingeSide();

        closedRotation = transform.localRotation;

        float direction = openingDirection == OpeningDirection.Inward
            ? 1f : -1f;

        openRotation = closedRotation *
            Quaternion.Euler(0f, openAngle * direction, 0f);

        isOpen = startsOpen;

        transform.localRotation = isOpen
            ? openRotation : closedRotation;

        if (doorHandle != null)
        {
            handleRestRotation = doorHandle.localRotation;

            handlePressedRotation = handleRestRotation *
                Quaternion.Euler(0f, 0f, handleAngle);
        }
    }

    public bool CanInteract(HorrorPlayerController player)
    {
        if (player == null || isAnimating) return false;

        if (locked && player.currentHeldItem is KeyItem) return true;

        if (player.blockDoorsAndDrawersWhenHoldingItem &&
            player.HasItemInHand)
        {
            return false;
        }

        return true;
    }

    public void OnInteractStart(
        HorrorPlayerController player, RaycastHit hit)
    {
        if (!CanInteract(player)) return;

        if (locked)
        {
            KeyItem key = player.currentHeldItem as KeyItem;

            if (key != null && !string.IsNullOrWhiteSpace(requiredKeyId) &&
                !string.IsNullOrWhiteSpace(key.keyId) &&
                string.Equals(key.keyId.Trim(), requiredKeyId.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                UnlockDoor();
                if (key.consumeOnUnlock)
                    player.ConsumeHeldItem();
            }
            else
            {
                StartCoroutine(AnimateLockedDoor());
            }

            player.ForceEndInteraction();
        }
        else
        {
            StartCoroutine(AnimateDoor(!isOpen));
        }
    }

    public void UnlockDoor()
    {
        if (!locked) return;
        locked = false;
        PlayDoorSound(unlockSound);
    }

    public void LockDoor()
    {
        locked = true;
    }

    private void ApplyHingeSide()
    {
        if (doorRoot == null) return;

        Vector3 scale = doorRoot.localScale;

        scale.x = Mathf.Abs(scale.x) *
            (hingeSide == HingeSide.Right ? 1f : -1f);

        doorRoot.localScale = scale;
    }

    private IEnumerator AnimateDoor(bool open)
    {
        isAnimating = true;

        PlayDoorSound(open ? openSound : closeSound);

        if (open)
        {
            yield return AnimateHandle(
                true, handlePressDuration);

            StartCoroutine(AnimateHandle(
                false, handleReleaseDuration));
        }

        Quaternion startRotation = transform.localRotation;

        Quaternion targetRotation = open
            ? openRotation : closedRotation;

        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / openDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.localRotation = Quaternion.Slerp(
                startRotation, targetRotation, t);

            yield return null;
        }

        transform.localRotation = targetRotation;

        isOpen = open;
        isAnimating = false;
    }

    private IEnumerator AnimateHandle(bool pressed, float duration)
    {
        if (doorHandle == null) yield break;

        Quaternion startRotation = doorHandle.localRotation;

        Quaternion targetRotation = pressed
            ? handlePressedRotation : handleRestRotation;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            doorHandle.localRotation = Quaternion.Slerp(
                startRotation, targetRotation, t);

            yield return null;
        }

        doorHandle.localRotation = targetRotation;
    }

    private IEnumerator AnimateLockedDoor()
    {
        isAnimating = true;

        PlayDoorSound(lockedSound);

        for (int i = 0; i < lockedAttempts; i++)
        {
            yield return AnimateHandle(
                true, lockedPressDuration);

            yield return AnimateHandle(
                false, lockedReleaseDuration);

            if (i < lockedAttempts - 1)
            {
                yield return new WaitForSeconds(
                    lockedAttemptInterval);
            }
        }

        isAnimating = false;
    }

    public void OnHoverEnter() { }

    public void OnHoverExit() { }

    public void OnInteractHold(
        HorrorPlayerController player, Vector2 mouseDelta)
    { }

    public void OnInteractEnd(HorrorPlayerController player) { }

    [ContextMenu("Apply Hinge Side")]
    private void PreviewHingeSide()
    {
        ApplyHingeSide();
    }
    private void PlayDoorSound(AudioClip clip)
    {
        if (doorAudioSource != null && clip != null)
        {
            doorAudioSource.PlayOneShot(clip);
        }
    }
}