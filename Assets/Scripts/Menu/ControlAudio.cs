using UnityEngine;
using UnityEngine.Audio;

public class ControlAudio : MonoBehaviour
{
    public static AudioMixerGroup GrupMusica { get; private set; }
    public static AudioMixerGroup GrupEfectes { get; private set; }

    static AudioMixer mixer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Arrenca()
    {
        mixer = Resources.Load<AudioMixer>("MixerJoc");
        if (mixer == null)
        {
            Debug.LogWarning("[ControlAudio] no trobo Assets/Resources/MixerJoc");
            return;
        }

        GrupMusica = BuscaGrup("Musica");
        GrupEfectes = BuscaGrup("Efectes");

        GameObject go = new GameObject("ControlAudio");
        DontDestroyOnLoad(go);
        go.AddComponent<ControlAudio>();
    }

    static AudioMixerGroup BuscaGrup(string nom)
    {
        AudioMixerGroup[] grups = mixer.FindMatchingGroups(nom);
        if (grups.Length > 0) return grups[0];
        Debug.LogWarning("[ControlAudio] el mixer no té el grup " + nom);
        return null;
    }

    void Start()
    {
        AplicaVolums();
    }

    void LateUpdate()
    {
        if (GrupEfectes == null) return;

        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (s.outputAudioMixerGroup == null)
                s.outputAudioMixerGroup = GrupEfectes;
    }

    public static void AplicaVolums()
    {
        if (mixer == null) return;
        PosaVolum("MusicVolume", PlayerPrefs.GetFloat("MusicVolume", 1f));
        PosaVolum("EffectsVolume", PlayerPrefs.GetFloat("EffectsVolume", 1f));
    }

    static void PosaVolum(string parametre, float valor)
    {
        valor = Mathf.Clamp01(valor);
        float db = valor <= 0.0001f ? -80f : Mathf.Log10(valor) * 20f;
        if (!mixer.SetFloat(parametre, db))
            Debug.LogWarning("[ControlAudio] el mixer no té el paràmetre exposat " + parametre);
    }
}