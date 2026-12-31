using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class FinalDemo : MonoBehaviour
{
    public const string NomEscena = "FinalDemo";

    [Header("Escenes")]
    public string escenaMenu = "MainMenu";

    [Header("Temps")]
    public float esperaInicial = 1.6f;
    public float tempsLletra = 0.07f;
    public float pausaEntreTextos = 0.9f;
    public float duradaFosa = 1.2f;

    [Header("So")]
    public AudioClip soTecla;
    [Range(0f, 1f)] public float volumTecla = 0.5f;

    TMP_Text gracies, continuara;
    CanvasGroup botons;
    Graphic fos;
    AudioSource font;
    bool sortint;

    public static void Carrega()
    {
        SceneManager.LoadScene(NomEscena);
    }

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        gracies = Busca<TMP_Text>("Gracies");
        continuara = Busca<TMP_Text>("Continuara");
        botons = Busca<CanvasGroup>("Botons");
        fos = Busca<Graphic>("FosNegre");

        if (gracies != null) gracies.maxVisibleCharacters = 0;
        if (continuara != null) continuara.maxVisibleCharacters = 0;
        if (botons != null)
        {
            botons.alpha = 0f;
            botons.interactable = false;
            botons.blocksRaycasts = false;
        }
        if (fos != null)
        {
            fos.raycastTarget = false;
            fos.color = new Color(0f, 0f, 0f, 1f);
        }

        font = gameObject.AddComponent<AudioSource>();
        font.playOnAwake = false;
        font.spatialBlend = 0f;

        Connecta("MenuButton", TornaAlMenu);
        Connecta("ExitButton", SurtDelJoc);
    }

    IEnumerator Start()
    {
        float f = 0f;
        while (f < duradaFosa)
        {
            f += Time.unscaledDeltaTime;
            if (fos != null) fos.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, f / duradaFosa));
            yield return null;
        }
        if (fos != null) fos.color = new Color(0f, 0f, 0f, 0f);

        yield return new WaitForSecondsRealtime(esperaInicial);
        yield return Escriu(gracies);
        yield return new WaitForSecondsRealtime(pausaEntreTextos);
        yield return Escriu(continuara);
        yield return new WaitForSecondsRealtime(pausaEntreTextos);

        if (botons == null) yield break;
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.unscaledDeltaTime;
            botons.alpha = Mathf.SmoothStep(0f, 1f, t / 0.8f);
            yield return null;
        }
        botons.alpha = 1f;
        botons.interactable = true;
        botons.blocksRaycasts = true;
    }

    IEnumerator Escriu(TMP_Text text)
    {
        if (text == null) yield break;

        text.ForceMeshUpdate();
        int total = text.textInfo.characterCount;
        for (int i = 1; i <= total; i++)
        {
            text.maxVisibleCharacters = i;
            if (!char.IsWhiteSpace(text.textInfo.characterInfo[i - 1].character) && soTecla != null)
            {
                font.pitch = Random.Range(0.9f, 1.1f);
                font.PlayOneShot(soTecla, volumTecla * (ControlAudio.GrupEfectes != null ? 1f : Mathf.Clamp01(PlayerPrefs.GetFloat("EffectsVolume", 1f))));
            }
            yield return new WaitForSecondsRealtime(tempsLletra * Random.Range(0.7f, 1.4f));
        }
        text.maxVisibleCharacters = 99999;
    }

    public void TornaAlMenu()
    {
        if (sortint) return;
        sortint = true;
        StartCoroutine(Fosa(() => SceneManager.LoadScene(escenaMenu)));
    }

    public void SurtDelJoc()
    {
        if (sortint) return;
        sortint = true;
        StartCoroutine(Fosa(() =>
        {
            Application.Quit();
            Debug.Log("Sortint del joc...");
        }));
    }

    IEnumerator Fosa(System.Action despres)
    {
        if (botons != null)
        {
            botons.interactable = false;
            botons.blocksRaycasts = false;
        }

        float t = 0f;
        while (t < duradaFosa)
        {
            t += Time.unscaledDeltaTime;
            if (fos != null) fos.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, t / duradaFosa));
            yield return null;
        }
        despres();
    }

    void Connecta(string nom, UnityEngine.Events.UnityAction accio)
    {
        Button b = Busca<Button>(nom);
        if (b != null) b.onClick.AddListener(accio);
    }

    T Busca<T>(string nom) where T : Component
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == nom) return t.GetComponent<T>();
        return null;
    }
}