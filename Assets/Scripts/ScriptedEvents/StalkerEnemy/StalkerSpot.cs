using UnityEngine;
using UnityEngine.Events;

public class StalkerSpot : MonoBehaviour
{
    public enum PeekSide
    {
        Esquerra,
        Dreta
    }

    [Header("Punts de Posició")]
    [Tooltip("On apareix l'enemic. Si es deixa buit, fa servir aquest mateix objecte (fletxa blava Z = cap on mira).")]
    public Transform spawnPoint;

    [Tooltip("Empty Object cap on fuig corrent abans de desaparèixer. Si és buit, desapareix després d'amagar-se.")]
    public Transform fleePoint;

    [Header("Tret de Cap / Cantonada (Corner Peek)")]
    [Tooltip("Activa la inclinació lateral per treure només el cap des d'un arbre o cantonada.")]
    public bool useCornerPeek = false;

    [Tooltip("Costat cap on s'inclina respecte a la direcció del SpawnPoint.")]
    public PeekSide peekSide = PeekSide.Dreta;

    [Tooltip("Graus d'inclinació lateral del cos.")]
    [Range(0f, 60f)]
    public float peekLeanAngle = 25f;

    [Tooltip("Desplaçament lateral en metres per sortir una mica darrere la cantonada/arbre.")]
    public float peekSideOffset = 0.35f;

    [Tooltip("Si és true, entra suaument inclinant-se; si és false, apareix ja inclinat.")]
    public bool animatePeekIn = true;
    public float peekInDuration = 0.45f;

    [Tooltip("Si és true, en ser descobert primer amaga el cap abans de córrer/desaparèixer.")]
    public bool retractBeforeFleeing = true;
    public float retractDuration = 0.22f;

    [Header("Comportament específic d'aquest punt")]
    [Tooltip("Si NO fa corner peek, gira suaument per mirar sempre cap al jugador mentre espera.")]
    public bool facePlayerWhileWaiting = true;

    [Tooltip("Si és true, només reacciona si el jugador l'està il·luminant amb la llanterna.")]
    public bool requireFlashlightOn = false;

    [Tooltip("Temps màxim d'espera abans de marxar sol si el jugador no el mira mai (0 = espera indefinida).")]
    public float maxWaitDuration = 0f;

    [Header("Events opcionals d'aquest punt")]
    public UnityEvent onSpotAppeared;
    public UnityEvent onSpotSpotted;
    public UnityEvent onSpotVanished;

    public Transform EffectiveSpawn => spawnPoint != null ? spawnPoint : transform;

    private void OnDrawGizmosSelected()
    {
        Transform sp = EffectiveSpawn;

        // Punt d'aparició (groc)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(sp.position, 0.35f);
        Gizmos.DrawRay(sp.position, sp.forward * 1.2f);

        Vector3 effectivePos = sp.position;
        Quaternion effectiveRot = sp.rotation;

        // Visualització del tret de cap (taronja)
        if (useCornerPeek)
        {
            float sideDir = peekSide == PeekSide.Dreta ? 1f : -1f;
            effectivePos = sp.position + sp.right * (peekSideOffset * sideDir);
            effectiveRot = sp.rotation * Quaternion.Euler(0f, 0f, -peekLeanAngle * sideDir);

            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawLine(sp.position, effectivePos);
            Gizmos.DrawWireSphere(effectivePos, 0.25f);
        }

        // Referència aproximada del cap (verd)
        Vector3 approxHeadPos = effectivePos + effectiveRot * new Vector3(0f, 1.6f, 0f);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(effectivePos, approxHeadPos);
        Gizmos.DrawWireSphere(approxHeadPos, 0.22f);

        // Trajectòria de fugida (vermell)
        if (fleePoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(sp.position, fleePoint.position);
            Gizmos.DrawWireSphere(fleePoint.position, 0.4f);
        }
    }
}