using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class BotonsMenu : MonoBehaviour
{
    [Header("Hover")]
    public float escalaHover = 1.12f;
    public float velocitatHover = 14f;
    public bool claudators = true;
    public bool teclejar = true;
    public float tempsTecla = 0.07f;
    public float saltTecla = 3f;
    public bool tremolor = true;
    public float tremolorMin = 1.5f;
    public float tremolorMax = 4f;
    public float forcaTremolor = 1.2f;

    [Header("Clic")]
    public string[] botonsVermells = { "PlayButton" };
    public Color colorVermell = new Color(0.7f, 0.04f, 0.04f, 1f);

    [Header("Sons")]
    public AudioClip soHover;
    public AudioClip soClic;
    [Range(0f, 1f)] public float volumHover = 0.5f;
    [Range(0f, 1f)] public float volumClic = 0.8f;

    class Boto
    {
        public Button boto;
        public RectTransform text;
        public TMP_Text tmp;
        public string original;
        public bool dins;
        public bool fixat;
        public bool marcat;
        public Vector2 posBase;
        public float salt;
        public float properTremolor, fiTremolor;
        public Coroutine rutina;
    }

    readonly List<Boto> botons = new List<Boto>();
    AudioSource font;

    void Awake()
    {
        font = gameObject.AddComponent<AudioSource>();
        font.playOnAwake = false;
        font.spatialBlend = 0f;
        font.ignoreListenerPause = true;
    }

    void Start()
    {
        foreach (Button b in GetComponentsInChildren<Button>(true))
            Prepara(b);

        foreach (TMP_Dropdown d in GetComponentsInChildren<TMP_Dropdown>(true))
        {
            EventTrigger et = Trigger(d.gameObject);
            TMP_Dropdown desp = d;
            Afegeix(et, EventTriggerType.PointerEnter, () => { if (desp.IsInteractable()) Sona(soHover, volumHover); });
            Afegeix(et, EventTriggerType.PointerClick, () => { if (desp.IsInteractable()) Sona(soClic, volumClic); });
            desp.onValueChanged.AddListener(_ => Sona(soClic, volumClic));
        }

        foreach (Slider s in GetComponentsInChildren<Slider>(true))
        {
            EventTrigger et = Trigger(s.gameObject);
            Afegeix(et, EventTriggerType.PointerUp, () => Sona(soClic, volumClic));
        }
    }

    void Prepara(Button b)
    {
        TMP_Text txt = b.GetComponentInChildren<TMP_Text>(true);
        if (txt == null) return;

        Boto h = new Boto { boto = b, text = txt.rectTransform, tmp = txt, original = txt.text };
        h.posBase = txt.rectTransform.anchoredPosition;
        botons.Add(h);
        if (claudators) PosaPas(h, 0);

        EventTrigger et = Trigger(b.gameObject);
        Afegeix(et, EventTriggerType.PointerEnter, () =>
        {
            h.dins = true;
            h.properTremolor = Time.unscaledTime + Random.Range(0.4f, 1.5f);
            if (b.IsInteractable()) Sona(soHover, volumHover);
        });
        Afegeix(et, EventTriggerType.PointerExit, () => h.dins = false);

        b.onClick.AddListener(() => Sona(soClic, volumClic));
        if (System.Array.IndexOf(botonsVermells, b.name) >= 0)
            b.onClick.AddListener(() => { h.fixat = true; PosaVermell(b); });
    }

    EventTrigger Trigger(GameObject go)
    {
        EventTrigger et = go.GetComponent<EventTrigger>();
        if (et == null) et = go.AddComponent<EventTrigger>();
        return et;
    }

    void Afegeix(EventTrigger et, EventTriggerType tipus, System.Action accio)
    {
        EventTrigger.Entry e = new EventTrigger.Entry { eventID = tipus };
        e.callback.AddListener(_ => accio());
        et.triggers.Add(e);
    }

    void Sona(AudioClip clip, float volum)
    {
        if (clip == null || font == null) return;
        float pref = ControlAudio.GrupEfectes != null ? 1f : Mathf.Clamp01(PlayerPrefs.GetFloat("EffectsVolume", 1f));
        font.PlayOneShot(clip, volum * pref);
    }

    void PosaVermell(Button b)
    {
        ColorBlock cb = b.colors;
        cb.normalColor = colorVermell;
        cb.highlightedColor = colorVermell;
        cb.pressedColor = colorVermell;
        cb.selectedColor = colorVermell;
        cb.disabledColor = colorVermell;
        b.colors = cb;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        float k = 1f - Mathf.Exp(-velocitatHover * dt);

        foreach (Boto h in botons)
        {
            if (h.text == null) continue;
            bool actiu = h.fixat || (h.dins && h.boto.IsInteractable());

            float s = Mathf.Lerp(h.text.localScale.x, actiu ? escalaHover : 1f, k);
            h.text.localScale = new Vector3(s, s, 1f);

            bool vol = actiu && claudators;
            if (vol != h.marcat)
            {
                h.marcat = vol;
                if (h.rutina != null) StopCoroutine(h.rutina);
                h.rutina = null;
                if (vol && teclejar) h.rutina = StartCoroutine(Teclejar(h));
                else PosaPas(h, vol ? 2 : 0);
            }

            h.salt = Mathf.Lerp(h.salt, 0f, 1f - Mathf.Exp(-25f * dt));
            Vector2 desp = new Vector2(0f, h.salt * saltTecla);
            if (tremolor && actiu && !h.fixat)
            {
                if (t >= h.properTremolor)
                {
                    h.fiTremolor = t + Random.Range(0.1f, 0.2f);
                    h.properTremolor = t + Random.Range(tremolorMin, tremolorMax);
                }
                if (t < h.fiTremolor)
                    desp += Random.insideUnitCircle * forcaTremolor;
            }
            h.text.anchoredPosition = h.posBase + desp;
        }
    }

    void PosaPas(Boto h, int pas)
    {
        string o = h.original;
        if (pas == 0) h.tmp.text = "<alpha=#00>[ <alpha=#FF>" + o + "<alpha=#00> ]";
        else if (pas == 1) h.tmp.text = "[ " + o + "<alpha=#00> ]";
        else h.tmp.text = "[ " + o + " ]";
    }

    IEnumerator Teclejar(Boto h)
    {
        PosaPas(h, 0);
        yield return new WaitForSecondsRealtime(tempsTecla * 0.5f);
        PosaPas(h, 1);
        h.salt = 1f;
        yield return new WaitForSecondsRealtime(tempsTecla);
        PosaPas(h, 2);
        h.salt = 1f;
        h.rutina = null;
    }

    void OnDisable()
    {
        foreach (Boto h in botons)
        {
            if (h.text != null)
            {
                h.text.localScale = Vector3.one;
                h.text.anchoredPosition = h.posBase;
            }
            if (h.tmp != null) h.tmp.text = h.original;
            h.marcat = false;
            h.dins = false;
            h.rutina = null;
        }
    }

    void OnEnable()
    {
        foreach (Boto h in botons)
            if (claudators && h.tmp != null) PosaPas(h, 0);
    }
}