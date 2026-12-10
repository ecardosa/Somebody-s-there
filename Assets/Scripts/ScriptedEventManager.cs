using System;
using System.Collections.Generic;
using UnityEngine;

public class ScriptedEventManager : MonoBehaviour
{
    public static ScriptedEventManager Instance { get; private set; }

    [Header("Referències Globals")]
    [Tooltip("Si es deixa buit, buscarà automàticament el HorrorPlayerController de l'escena.")]
    public HorrorPlayerController player;

    [Header("Depuració (Només lectura)")]
    [Tooltip("IDs dels esdeveniments que ja s'han executat en aquesta partida.")]
    [SerializeField] private List<string> completedEventIds = new List<string>();

    [Tooltip("Nombre d'esdeveniments en curs actualment.")]
    [SerializeField] private int activeEventsCount = 0;

    // --- Registres interns ---
    private readonly Dictionary<string, ScriptedEvent> registeredEvents = new Dictionary<string, ScriptedEvent>();
    private readonly HashSet<string> completedEventsSet = new HashSet<string>();

    // --- Bus d'esdeveniments globals (subscripció per codi) ---
    public event Action<string> OnEventStarted;
    public event Action<string> OnEventCompleted;
    public event Action<string> OnCustomSignal;

    public event Action<PeepholeInteractable> OnPeepholeEntered;
    public event Action<PeepholeInteractable> OnPeepholeExited;
    public event Action<PickupItem> OnItemPickedUp;
    public event Action<PickupItem> OnItemDropped;
    public event Action<PickupItem> OnItemStolen;
    public event Action<string> OnZoneEntered;
    public event Action<string> OnZoneExited;

    public bool IsAnyEventRunning => activeEventsCount > 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (player == null)
        {
            player = FindFirstObjectByType<HorrorPlayerController>();
        }
    }

    // =========================================================================
    // REGISTRE I EXECUCIÓ D'ESDEVENIMENTS
    // =========================================================================

    public void RegisterEvent(ScriptedEvent scriptedEvent)
    {
        if (scriptedEvent == null || string.IsNullOrWhiteSpace(scriptedEvent.eventId)) return;

        if (!registeredEvents.ContainsKey(scriptedEvent.eventId))
        {
            registeredEvents.Add(scriptedEvent.eventId, scriptedEvent);
        }
        else
        {
            Debug.LogWarning($"ScriptedEventManager: Ja existeix un esdeveniment registrat amb l'ID '{scriptedEvent.eventId}'.");
        }
    }

    public void UnregisterEvent(ScriptedEvent scriptedEvent)
    {
        if (scriptedEvent == null || string.IsNullOrWhiteSpace(scriptedEvent.eventId)) return;

        if (registeredEvents.TryGetValue(scriptedEvent.eventId, out ScriptedEvent existing) && existing == scriptedEvent)
        {
            registeredEvents.Remove(scriptedEvent.eventId);
        }
    }

    /// <summary>
    /// Intenta disparar un ScriptedEvent registrat a partir del seu ID.
    /// </summary>
    public bool TriggerEventById(string eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId)) return false;

        if (registeredEvents.TryGetValue(eventId, out ScriptedEvent targetEvent))
        {
            return targetEvent.TryTrigger();
        }

        Debug.LogWarning($"ScriptedEventManager: No s'ha trobat cap ScriptedEvent amb l'ID '{eventId}'.");
        return false;
    }

    public bool HasEventCompleted(string eventId)
    {
        return !string.IsNullOrWhiteSpace(eventId) && completedEventsSet.Contains(eventId);
    }

    public bool AreAllEventsCompleted(List<string> requiredIds)
    {
        if (requiredIds == null || requiredIds.Count == 0) return true;

        for (int i = 0; i < requiredIds.Count; i++)
        {
            if (!completedEventsSet.Contains(requiredIds[i]))
            {
                return false;
            }
        }
        return true;
    }

    internal void NotifyEventStarted(ScriptedEvent scriptedEvent)
    {
        activeEventsCount++;
        if (!string.IsNullOrWhiteSpace(scriptedEvent.eventId))
        {
            OnEventStarted?.Invoke(scriptedEvent.eventId);
        }
    }

    internal void NotifyEventCompleted(ScriptedEvent scriptedEvent)
    {
        activeEventsCount = Mathf.Max(0, activeEventsCount - 1);

        if (!string.IsNullOrWhiteSpace(scriptedEvent.eventId))
        {
            if (completedEventsSet.Add(scriptedEvent.eventId))
            {
                completedEventIds.Add(scriptedEvent.eventId);
            }
            OnEventCompleted?.Invoke(scriptedEvent.eventId);
        }
    }

    // =========================================================================
    // NOTIFICACIONS D'ACCIONS DEL JOC (EMESES PELS ALTRES SCRIPTS)
    // =========================================================================

    public void RaiseCustomSignal(string signalId) => OnCustomSignal?.Invoke(signalId);
    public void NotifyPeepholeEntered(PeepholeInteractable peephole) => OnPeepholeEntered?.Invoke(peephole);
    public void NotifyPeepholeExited(PeepholeInteractable peephole) => OnPeepholeExited?.Invoke(peephole);
    public void NotifyItemPickedUp(PickupItem item) => OnItemPickedUp?.Invoke(item);
    public void NotifyItemDropped(PickupItem item) => OnItemDropped?.Invoke(item);
    public void NotifyItemStolen(PickupItem item) => OnItemStolen?.Invoke(item);
    public void NotifyZoneEntered(string zoneId) => OnZoneEntered?.Invoke(zoneId);
    public void NotifyZoneExited(string zoneId) => OnZoneExited?.Invoke(zoneId);
}