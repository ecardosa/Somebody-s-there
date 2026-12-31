using UnityEngine;
using UnityEngine.UI;

public class MusicaMenu : MonoBehaviour
{
    [Header("Música")]
    public AudioClip musicaInici;
    public AudioClip musicaBucle;
    [Range(0f, 1f)] public float volumMusica = 0.5f;

    [Header("Ambient")]
    public AudioClip ambient;
    [Range(0f, 1f)] public float volumAmbient = 0.35f;
    public AudioReverbPreset reverbAmbient = AudioReverbPreset.StoneCorridor;

    [Header("Goteig")]
    public AudioClip goteig;
    [Range(0f, 1f)] public float volumGoteig = 0.12f;
    public AudioReverbPreset reverbGoteig = AudioReverbPreset.Cave;

    [Header("Fosa")]
    public float entrada = 3f;
    public string nomFos = "FosNegre";

    [Header("Prova")]
    public bool avisarConsola = true;

    static bool iniciSonat;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinicia()
    {
        iniciSonat = false;
    }

    AudioSource fontAmbient, fontGoteig, fontInici, fontBucle;
    Graphic fos;
    float inici;
    double fiInici;
    string estat = "";
    int mostraAnterior;

    void Awake()
    {
        fontAmbient = CreaFont("Ambient", ambient, reverbAmbient);
        fontGoteig = CreaFont("Goteig", goteig, reverbGoteig);
        PreparaMusica();

        GameObject go = GameObject.Find(nomFos);
        if (go != null) fos = go.GetComponent<Graphic>();

        inici = Time.unscaledTime;
        Aplica();
    }

    AudioSource CreaFont(string nom, AudioClip clip, AudioReverbPreset preset)
    {
        if (clip == null) return null;

        AudioSource s = NovaFont(nom, clip, true);

        AudioReverbFilter r = s.gameObject.AddComponent<AudioReverbFilter>();
        r.reverbPreset = preset;

        s.time = Random.Range(0f, clip.length * 0.5f);
        s.Play();
        return s;
    }

    AudioSource NovaFont(string nom, AudioClip clip, bool bucle)
    {
        GameObject go = new GameObject(nom);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = bucle;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        s.volume = 0f;
        s.outputAudioMixerGroup = ControlAudio.GrupMusica;
        return s;
    }

    void PreparaMusica()
    {
        double comenca = AudioSettings.dspTime + 0.2;

        if (musicaInici != null && !iniciSonat)
        {
            fontInici = NovaFont("MusicaInici", musicaInici, false);
            fontInici.PlayScheduled(comenca);
            comenca += (double)musicaInici.samples / musicaInici.frequency;
        }
        fiInici = comenca;
        iniciSonat = true;

        if (musicaBucle != null)
        {
            fontBucle = NovaFont("MusicaBucle", musicaBucle, true);
            fontBucle.PlayScheduled(comenca);
        }
    }

    void Update()
    {
        Aplica();
        Avisa();
    }

    void Avisa()
    {
        if (!avisarConsola) return;

        if (fontInici != null && AudioSettings.dspTime < fiInici)
        {
            if (estat != "inici")
            {
                estat = "inici";
                Debug.Log("[MusicaMenu] sona INICI (" + Temps(musicaInici.length) + ")");
            }
            return;
        }

        if (fontBucle == null || AudioSettings.dspTime < fiInici) return;

        int mostra = fontBucle.timeSamples;
        if (estat != "bucle")
        {
            estat = "bucle";
            Debug.Log("[MusicaMenu] sona BUCLE (" + Temps(musicaBucle.length) + ")");
        }
        else if (mostra < mostraAnterior)
        {
            Debug.Log("[MusicaMenu] el BUCLE torna a comen\u00E7ar");
        }
        mostraAnterior = mostra;
    }

    void Aplica()
    {
        float entra = entrada > 0f ? Mathf.Clamp01((Time.unscaledTime - inici) / entrada) : 1f;
        float surt = fos != null ? 1f - fos.color.a : 1f;
        float pref = ControlAudio.GrupMusica != null ? 1f : Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", 1f));
        float m = pref * entra * surt;

        if (fontAmbient != null) fontAmbient.volume = volumAmbient * m;
        if (fontGoteig != null) fontGoteig.volume = volumGoteig * m;
        if (fontInici != null) fontInici.volume = volumMusica * m;
        if (fontBucle != null) fontBucle.volume = volumMusica * m;
    }

    string Temps(float s)
    {
        int t = Mathf.FloorToInt(s);
        return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
    }
}