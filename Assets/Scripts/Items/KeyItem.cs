using UnityEngine;

public class KeyItem : PickupItem
{
    [Header("Configuració de la Clau")]
    [Tooltip("Identificador únic de la clau. Ha de coincidir amb el 'Required Key Id' de la porta.")]
    public string keyId = "Clau_01";

    [Tooltip("Si és true, la clau desapareix de la mà en obrir la porta. Si és false, la continues portant.")]
    public bool consumeOnUnlock = true;
}