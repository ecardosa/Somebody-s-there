using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class ForcedStalkerLookEvent : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HorrorPlayerController playerController;
    [SerializeField] private Camera playerCamera;
    [Tooltip("Opcional: si es deixa buit, detecta automàticament el pare de playerCamera.")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private StalkerEnemy stalkerEnemy;
    [SerializeField] private StalkerSpot targetSpot;

    [Header("Camera Look Settings")]
    [Tooltip("Temps que triga la càmera a girar cap a l'stalker.")]
    [SerializeField] private float turnDuration = 0.65f;

    [Tooltip("Segons que mantenim la càmera bloquejada després que l'stalker fugi.")]
    [SerializeField] private float postSpottedHoldTime = 1.0f;

    [Tooltip("Temps per anivellar la mirada abans de tornar el control al jugador.")]
    [SerializeField] private float returnPitchDuration = 0.25f;

    [Tooltip("Temps màxim de seguretat esperant la detecció (evita bloquejos si algun objecte tapa la visió).")]
    [SerializeField] private float maxWaitForSpotTimeout = 2.5f;

    [Header("Events")]
    [SerializeField] private UnityEvent onStalkerSequenceFinished;

    private bool hasBeenSpotted = false;
    private bool isRunning = false;

    private void OnEnable()
    {
        if (targetSpot != null)
        {
            targetSpot.onSpotSpotted.AddListener(OnStalkerSpotted);
        }
    }

    private void OnDisable()
    {
        if (targetSpot != null)
        {
            targetSpot.onSpotSpotted.RemoveListener(OnStalkerSpotted);
        }
    }

    private void OnStalkerSpotted()
    {
        hasBeenSpotted = true;
    }

    // Mètode públic per connectar a CookiePickup -> On Cookies Picked Up.
    public void TriggerForcedLookIfNotSpotted()
    {
        // Si el jugador ja l'ha vist de camí al cotxe, no forcem res.
        if (hasBeenSpotted || isRunning)
            return;

        if (stalkerEnemy == null || !stalkerEnemy.IsActiveInWorld)
            return;

        if (playerController == null || playerCamera == null)
        {
            Debug.LogWarning("ForcedStalkerLookEvent: Falten referències del Player o la Càmera.");
            return;
        }

        StartCoroutine(ForceLookRoutine());
    }

    private Transform GetPitchTarget()
    {
        if (cameraPivot != null)
            return cameraPivot;

        Transform parent = playerCamera.transform.parent;
        if (parent != null && parent != playerController.transform)
            return parent;

        return playerCamera.transform;
    }

    private IEnumerator ForceLookRoutine()
    {
        isRunning = true;

        // 1. Bloquegem el control del jugador.
        playerController.enabled = false;

        Transform playerTransform = playerController.transform;
        Transform pitchTarget = GetPitchTarget();

        Quaternion startPlayerRot = playerTransform.rotation;
        Quaternion startPitchRot = pitchTarget.localRotation;
        Quaternion startCamLocalRot = playerCamera.transform.localRotation;

        // 2. Girem suaument el cos (horitzontal) i el cameraPivot (vertical) cap al cap de l'stalker.
        float elapsed = 0f;
        while (elapsed < turnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / turnDuration));

            GetTargetRotations(out Quaternion targetPlayerRot, out Quaternion targetPitchLocalRot);

            playerTransform.rotation = Quaternion.Slerp(startPlayerRot, targetPlayerRot, t);
            pitchTarget.localRotation = Quaternion.Slerp(startPitchRot, targetPitchLocalRot, t);

            if (pitchTarget != playerCamera.transform)
            {
                playerCamera.transform.localRotation = Quaternion.Slerp(startCamLocalRot, Quaternion.identity, t);
            }

            yield return null;
        }

        // 3. Mantenim la mirada clavada fins que StalkerEnemy detecti el jugador i fugi.
        float waitElapsed = 0f;
        while (!hasBeenSpotted && waitElapsed < maxWaitForSpotTimeout)
        {
            waitElapsed += Time.deltaTime;

            GetTargetRotations(out Quaternion targetPlayerRot, out Quaternion targetPitchLocalRot);
            playerTransform.rotation = targetPlayerRot;
            pitchTarget.localRotation = targetPitchLocalRot;

            if (pitchTarget != playerCamera.transform)
            {
                playerCamera.transform.localRotation = Quaternion.identity;
            }

            yield return null;
        }

        // 4. Pausa breu perquè el jugador vegi l'stalker sortir corrent cap als arbres.
        if (postSpottedHoldTime > 0f)
        {
            yield return new WaitForSeconds(postSpottedHoldTime);
        }

        // 5. Anivellem suaument el pitch abans de fer ResetPlayerControl() perquè no faci salt.
        Quaternion endPitchRot = pitchTarget.localRotation;
        float pitchElapsed = 0f;
        while (pitchElapsed < returnPitchDuration)
        {
            pitchElapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pitchElapsed / returnPitchDuration));
            pitchTarget.localRotation = Quaternion.Slerp(endPitchRot, Quaternion.identity, t);
            yield return null;
        }

        pitchTarget.localRotation = Quaternion.identity;

        // 6. Tornem el control al jugador.
        playerController.ResetPlayerControl();
        playerController.enabled = true;

        isRunning = false;
        onStalkerSequenceFinished?.Invoke();
    }

    private void GetTargetRotations(out Quaternion targetPlayerRot, out Quaternion targetPitchLocalRot)
    {
        Vector3 headWorldPos = stalkerEnemy.transform.TransformPoint(stalkerEnemy.headLocalOffset);
        Vector3 toHead = headWorldPos - playerCamera.transform.position;

        Vector3 flatDir = new Vector3(toHead.x, 0f, toHead.z);
        targetPlayerRot = flatDir.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(flatDir.normalized, Vector3.up)
            : playerController.transform.rotation;

        float horizontalDist = flatDir.magnitude;
        float targetPitch = -Mathf.Atan2(toHead.y, horizontalDist) * Mathf.Rad2Deg;
        targetPitchLocalRot = Quaternion.Euler(targetPitch, 0f, 0f);
    }
}