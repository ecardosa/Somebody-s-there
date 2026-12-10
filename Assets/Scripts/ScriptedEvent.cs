using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class ScriptedEvent : MonoBehaviour
{
    [Header("Identificació i Condicions")]
    [Tooltip("Identificador únic d'aquest esdeveniment (ex: 'PeepholeScare_01', 'RatTutorial').")]
    public string eventId = "Event_01";

    [Tooltip("Si és true, només es podrà executar una vegada.")]
    public bool playOnce = true;

    [Tooltip("Si és true, no s'executarà si ja hi ha un altre esdeveniment en marxa.")]
    public bool blockIfAnotherEventRunning = false;

    [Tooltip("IDs d'esdeveniments que s'han d'haver completat abans que aquest es pugui disparar.")]
    public List<string> requiredCompletedEvents = new List<string>();

    [Tooltip("Retard en segons abans d'executar l'acció un cop disparat.")]
    public float startDelay = 0f;

    [Header("Subscripció automàtica (Opcional)")]
    [Tooltip("Es dispara automàticament quan el manager rep aquest senyal personalitzat o ID de zona.")]
    public string listenToSignalOrZoneId = "";

    [Tooltip("Es dispara automàticament en sortir d'aquest forat en específic.")]
    public PeepholeInteractable listenToPeepholeExit;

    [Header("Accions d'Inspector (UnityEvents)")]
    public UnityEvent onEventStart;
    public UnityEvent onEventComplete;

    public bool IsRunning { get; private set; }
    public bool HasPlayed { get; private set; }

    protected HorrorPlayerController Player => ScriptedEventManager.Instance != null
        ? ScriptedEventManager.Instance.player
        : null;

    protected virtual void OnEnable()
    {
        if (ScriptedEventManager.Instance != null)
        {
            RegisterWithManager();
        }
    }

    protected virtual void Start()
    {
        // Per si ScriptedEventManager s'ha inicialitzat després d'OnEnable
        RegisterWithManager();
    }

    protected virtual void OnDisable()
    {
        if (ScriptedEventManager.Instance == null) return;

        ScriptedEventManager.Instance.UnregisterEvent(this);
        ScriptedEventManager.Instance.OnCustomSignal -= HandleSignalOrZone;
        ScriptedEventManager.Instance.OnZoneEntered -= HandleSignalOrZone;
        ScriptedEventManager.Instance.OnPeepholeExited -= HandlePeepholeExited;
    }

    private void RegisterWithManager()
    {
        if (ScriptedEventManager.Instance == null) return;

        ScriptedEventManager.Instance.RegisterEvent(this);

        // Evitem subscripcions duplicades restant abans de sumar
        ScriptedEventManager.Instance.OnCustomSignal -= HandleSignalOrZone;
        ScriptedEventManager.Instance.OnZoneEntered -= HandleSignalOrZone;
        ScriptedEventManager.Instance.OnPeepholeExited -= HandlePeepholeExited;

        ScriptedEventManager.Instance.OnCustomSignal += HandleSignalOrZone;
        ScriptedEventManager.Instance.OnZoneEntered += HandleSignalOrZone;
        ScriptedEventManager.Instance.OnPeepholeExited += HandlePeepholeExited;
    }

    private void HandleSignalOrZone(string id)
    {
        if (!string.IsNullOrWhiteSpace(listenToSignalOrZoneId) && id == listenToSignalOrZoneId)
        {
            TryTrigger();
        }
    }

    private void HandlePeepholeExited(PeepholeInteractable exitedHole)
    {
        if (listenToPeepholeExit != null && exitedHole == listenToPeepholeExit)
        {
            TryTrigger();
        }
    }

    /// <summary>
    /// Comprova si es compleixen totes les condicions per executar l'esdeveniment.
    /// </summary>
    public virtual bool CanTrigger()
    {
        if (IsRunning) return false;
        if (playOnce && HasPlayed) return false;

        if (ScriptedEventManager.Instance != null)
        {
            if (blockIfAnotherEventRunning && ScriptedEventManager.Instance.IsAnyEventRunning)
            {
                return false;
            }

            if (!ScriptedEventManager.Instance.AreAllEventsCompleted(requiredCompletedEvents))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Mètode principal per disparar l'esdeveniment des de Triggers, UnityEvents o codi.
    /// </summary>
    public bool TryTrigger()
    {
        if (!CanTrigger()) return false;

        StartCoroutine(RunEventRoutine());
        return true;
    }

    /// <summary>
    /// Versió void per poder connectar-la directament a UnityEvents a l'Inspector.
    /// </summary>
    public void TriggerFromInspector()
    {
        TryTrigger();
    }

    private IEnumerator RunEventRoutine()
    {
        IsRunning = true;
        HasPlayed = true;

        ScriptedEventManager.Instance?.NotifyEventStarted(this);

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        onEventStart?.Invoke();

        yield return StartCoroutine(ExecuteEvent());

        onEventComplete?.Invoke();

        IsRunning = false;
        ScriptedEventManager.Instance?.NotifyEventCompleted(this);
    }

    /// <summary>
    /// Sobreescriu aquest mètode en subclasses per programar seqüències passo a pas amb corrutines.
    /// </summary>
    protected virtual IEnumerator ExecuteEvent()
    {
        yield break;
    }
}