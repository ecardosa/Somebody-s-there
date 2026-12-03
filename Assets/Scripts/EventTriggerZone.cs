using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EventTriggerZone : MonoBehaviour
{
    [Header("Configuració de la Zona")]
    [Tooltip("ID opcional que s'enviarà al ScriptedEventManager en entrar/sortir.")]
    public string zoneId = "";

    [Tooltip("Esdeveniment directe a disparar en entrar (opcional si fas servir zoneId).")]
    public ScriptedEvent targetEvent;

    [Tooltip("Si és true, només es dispara si el jugador porta un objecte a la mà.")]
    public bool requireHoldingItem = false;

    [Tooltip("Desactiva el trigger un cop s'ha disparat.")]
    public bool disableAfterTrigger = true;

    private bool hasTriggered = false;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (disableAfterTrigger && hasTriggered) return;

        HorrorPlayerController player = other.GetComponentInParent<HorrorPlayerController>();
        if (player == null) return;

        if (requireHoldingItem && !player.HasItemInHand) return;

        hasTriggered = true;

        if (!string.IsNullOrWhiteSpace(zoneId))
        {
            ScriptedEventManager.Instance?.NotifyZoneEntered(zoneId);
        }

        if (targetEvent != null)
        {
            targetEvent.TryTrigger();
        }

        if (disableAfterTrigger)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (string.IsNullOrWhiteSpace(zoneId)) return;

        HorrorPlayerController player = other.GetComponentInParent<HorrorPlayerController>();
        if (player != null)
        {
            ScriptedEventManager.Instance?.NotifyZoneExited(zoneId);
        }
    }
}