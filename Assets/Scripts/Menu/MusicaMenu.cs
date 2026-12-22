using UnityEngine;
using UnityEngine.UI;

public class MusicaMenu : MonoBehaviour
{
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

    AudioSource fontAmbient, fontGoteig;
    Graphic fos;
    float inici;

    void Awake()
    {
        fontAmbient = CreaFont("Ambient", ambient, reverbAmbient);
        fontGoteig = CreaFont("Goteig", goteig, reverbGoteig);

        GameObject go = GameObject.Find(nomFos);
        if (go != null) fos = go.GetComponent<Graphic>();

        inici = Time.unscaledTime;
        Aplica();
    }

    AudioSource CreaFont(string nom, AudioClip clip, AudioReverbPreset preset)
    {
        if (clip == null) return null;

        GameObject go = new GameObject(nom);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        s.volume = 0f;

        AudioReverbFilter r = go.AddComponent<AudioReverbFilter>();
        r.reverbPreset = preset;

        s.time = Random.Range(0f, clip.length * 0.5f);
        s.Play();
        return s;
    }

    void Update()
    {
        Aplica();
    }

    void Aplica()
    {
        float entra = entrada > 0f ? Mathf.Clamp01((Time.unscaledTime - inici) / entrada) : 1f;
        float surt = fos != null ? 1f - fos.color.a : 1f;
        float m = Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", 1f)) * entra * surt;

        if (fontAmbient != null) fontAmbient.volume = volumAmbient * m;
        if (fontGoteig != null) fontGoteig.volume = volumGoteig * m;
    }
}
