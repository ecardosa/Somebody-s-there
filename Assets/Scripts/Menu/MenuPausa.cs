using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

public class MenuPausa : MonoBehaviour
{
    public static bool EnPausa { get; private set; }

    [Header("Sortir")]
    public string escenaMenu = "MainMenu";
    public bool sortirDelJoc = false;

    [Header("Animació")]
    public float durada = 0.25f;
    public float duradaSortida = 0.8f;

    [Header("Jugador")]
    public string[] componentsADesactivar = { "HorrorPlayerController", "DynamoFlashlight" };

    CanvasGroup arrel, panellPausa, panellOpcions;
    Graphic fos;
    bool opcionsObertes;
    bool sortint;
    float timeScaleAbans = 1f;
    CursorLockMode cursorAbans;
    bool cursorVisibleAbans;
    readonly List<Behaviour> desactivats = new List<Behaviour>();
    Coroutine transicio;

    void Awake()
    {
        arrel = GetComponent<CanvasGroup>();
        if (arrel == null) arrel = gameObject.AddComponent<CanvasGroup>();
        panellPausa = Busca<CanvasGroup>("PausaPanel");
        panellOpcions = Busca<CanvasGroup>("OptionsPanel");
        fos = Busca<Graphic>("FosPausa");

        Posa(arrel, 0f, false);
        Posa(panellPausa, 1f, true);
        Posa(panellOpcions, 0f, false);
        if (fos != null)
        {
            fos.raycastTarget = false;
            fos.color = new Color(0f, 0f, 0f, 0f);
        }

        AsseguraEventSystem();

        Connecta("ContinueButton", Continua);
        Connecta("OptionsButton", ObreOpcions);
        Connecta("ExitButton", Sortir);
        Connecta("BackButton", TancaOpcions);
    }

    void Update()
    {
        if (sortint || !EscPremut()) return;

        if (!EnPausa) Pausa();
        else if (opcionsObertes) TancaOpcions();
        else Continua();
    }

    public void Pausa()
    {
        if (EnPausa || sortint) return;
        EnPausa = true;

        timeScaleAbans = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        cursorAbans = Cursor.lockState;
        cursorVisibleAbans = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        DesactivaJugador();

        opcionsObertes = false;
        Posa(panellPausa, 1f, true);
        Posa(panellOpcions, 0f, false);
        Canvia(Fon(arrel, 1f, true));
    }

    public void Continua()
    {
        if (!EnPausa || sortint) return;

        Time.timeScale = timeScaleAbans;
        AudioListener.pause = false;
        Cursor.lockState = cursorAbans;
        Cursor.visible = cursorVisibleAbans;
        ReactivaJugador();

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        EnPausa = false;
        opcionsObertes = false;
        Canvia(Fon(arrel, 0f, false));
    }

    public void ObreOpcions()
    {
        if (!EnPausa || opcionsObertes || panellOpcions == null) return;
        opcionsObertes = true;
        Canvia(Creua(panellPausa, panellOpcions));
    }

    public void TancaOpcions()
    {
        if (!opcionsObertes) return;
        opcionsObertes = false;
        Canvia(Creua(panellOpcions, panellPausa));
    }

    public void Sortir()
    {
        if (sortint) return;
        sortint = true;
        StartCoroutine(Surt());
    }

    IEnumerator Surt()
    {
        Posa(panellPausa, panellPausa != null ? panellPausa.alpha : 0f, false);
        Posa(panellOpcions, panellOpcions != null ? panellOpcions.alpha : 0f, false);

        float t = 0f;
        while (t < duradaSortida)
        {
            t += Time.unscaledDeltaTime;
            if (fos != null) fos.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, t / duradaSortida));
            yield return null;
        }

        Time.timeScale = 1f;
        AudioListener.pause = false;
        EnPausa = false;

        if (sortirDelJoc)
        {
            Application.Quit();
            Debug.Log("Sortint del joc...");
        }
        else
        {
            SceneManager.LoadScene(escenaMenu);
        }
    }

    void Canvia(IEnumerator nova)
    {
        if (transicio != null) StopCoroutine(transicio);
        transicio = StartCoroutine(nova);
    }

    IEnumerator Fon(CanvasGroup g, float fi, bool actiu)
    {
        if (g == null) yield break;
        Posa(g, g.alpha, actiu);
        float inici = g.alpha;
        float t = 0f;
        while (t < durada)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(inici, fi, Mathf.SmoothStep(0f, 1f, t / durada));
            yield return null;
        }
        g.alpha = fi;
        transicio = null;
    }

    IEnumerator Creua(CanvasGroup surt, CanvasGroup entra)
    {
        Posa(surt, surt != null ? surt.alpha : 0f, false);
        Posa(entra, entra != null ? entra.alpha : 0f, false);

        float t = 0f;
        while (t < durada)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / durada);
            if (surt != null) surt.alpha = 1f - k;
            if (entra != null) entra.alpha = k;
            yield return null;
        }
        Posa(surt, 0f, false);
        Posa(entra, 1f, true);
        transicio = null;
    }

    void Posa(CanvasGroup g, float alfa, bool actiu)
    {
        if (g == null) return;
        g.alpha = alfa;
        g.interactable = actiu;
        g.blocksRaycasts = actiu;
    }

    void DesactivaJugador()
    {
        desactivats.Clear();
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (mb == null || !mb.enabled) continue;
            if (System.Array.IndexOf(componentsADesactivar, mb.GetType().Name) < 0) continue;
            mb.enabled = false;
            desactivats.Add(mb);
        }
    }

    void ReactivaJugador()
    {
        foreach (Behaviour b in desactivats)
            if (b != null) b.enabled = true;
        desactivats.Clear();
    }

    bool EscPremut()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void AsseguraEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        InputSystemUIInputModule modul = go.AddComponent<InputSystemUIInputModule>();
        modul.AssignDefaultActions();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    void Connecta(string nom, UnityEngine.Events.UnityAction accio)
    {
        Button b = Busca<Button>(nom);
        if (b != null) b.onClick.AddListener(accio);
        else Debug.LogWarning("[MenuPausa] no trobo " + nom);
    }

    T Busca<T>(string nom) where T : Component
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == nom) return t.GetComponent<T>();
        return null;
    }

    void OnDestroy()
    {
        if (EnPausa)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            EnPausa = false;
        }
    }
}
