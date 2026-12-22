using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class FlashlightMenu : MonoBehaviour
{
    [Header("Llum")]
    public Texture cookieLlum;
    [Range(0.5f, 3f)] public float guanyCookie = 2.5f;
    public float diametre = 600f;
    [Range(0f, 1f)] public float foscor = 0.95f;
    [Range(0.1f, 0.95f)] public float voraSuau = 0.55f;
    public float suavitat = 10f;
    public Color colorFoscor = new Color(0.01f, 0.015f, 0.012f);

    [Header("Parpelleig")]
    [Range(0f, 0.3f)] public float parpelleig = 0.06f;
    public float pausaMin = 3f;
    public float pausaMax = 7f;

    [Header("Fallades")]
    public bool fallades = true;
    public float falladaMin = 8f;
    public float falladaMax = 15f;
    public bool encesaInicial = true;
    public float esperaEncesa = 0.7f;
    [Range(0f, 1f)] public float forcaFallada = 1f;

    [Header("Opcions")]
    public string nomOpcions = "OptionsPanel";
    public float diametreOpcions = 1600f;
    [Range(0f, 1f)] public float foscorOpcions = 0.35f;

    [Header("Cursor")]
    public bool mostrarAnell = true;
    public float midaAnell = 26f;

    [Header("Llanterna i feix")]
    public string nomModel = "MenuLinterna";
    public Vector2 posicioLlanterna = new Vector2(280f, 40f);
    public float midaLlanterna = 420f;
    public Vector3 eixLlum = Vector3.up;
    [Range(0.1f, 3f)] public float profunditat = 0.6f;
    [Range(0f, 1f)] public float brillModel = 0.35f;
    [Range(0f, 0.3f)] public float intensitatFeix = 0.05f;

    public string[] nomsBotons = { "PlayButton", "OptionsButton", "ExitButton", "BackButton" };

    Canvas canvas;
    RawImage foscorImg;
    Image vel;
    RawImage anell;
    Texture2D texForat, texForatInvers, texAnell;
    Color32[] pxForat;
    float foscorInvers = -1f;
    RawImage apagadaImg;
    Vector2 posLlum;
    float properaBaixada, finalBaixada;
    float apagada;

    RawImage feix, imgModel;
    Texture2D texFeix;
    Transform pivotModel;
    Camera camModel;
    RenderTexture rtModel;
    Graphic fosa;
    CanvasGroup grupOpcions;
    float modeOpcions;

    Coroutine rutinaFallades;
    bool morta;

    float migLlarg;
    const int capaModel = 31;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[FlashlightMenu] no estic dins d'un Canvas");
            enabled = false;
            return;
        }

        texForat = cookieLlum != null ? ForatDesDeCookie(cookieLlum, 256) : CreaForat(256);
        foscorImg = CreaCapa("Linterna_Foscor").gameObject.AddComponent<RawImage>();
        foscorImg.texture = texForat;
        foscorImg.raycastTarget = false;

        apagadaImg = CreaCapa("Linterna_Apagada").gameObject.AddComponent<RawImage>();
        apagadaImg.texture = texForatInvers;
        apagadaImg.raycastTarget = false;
        RefaInvers(foscor);

        texFeix = CreaFeix(256, 64);
        RectTransform rtFeix = CreaCapa("Linterna_Feix");
        rtFeix.anchorMin = rtFeix.anchorMax = Vector2.zero;
        rtFeix.pivot = new Vector2(0f, 0.5f);
        feix = rtFeix.gameObject.AddComponent<RawImage>();
        feix.texture = texFeix;
        feix.raycastTarget = false;

        RectTransform rtModelUI = CreaCapa("Linterna_Model");
        rtModelUI.anchorMin = rtModelUI.anchorMax = Vector2.zero;
        rtModelUI.pivot = new Vector2(0.5f, 0.5f);
        imgModel = rtModelUI.gameObject.AddComponent<RawImage>();
        imgModel.raycastTarget = false;
        PreparaModel();

        GameObject cine = GameObject.Find("FosNegre");
        if (cine != null) fosa = cine.GetComponent<Graphic>();

        vel = CreaCapa("Linterna_Parpelleig").gameObject.AddComponent<Image>();
        vel.color = new Color(0f, 0f, 0f, 0f);
        vel.raycastTarget = false;

        texAnell = CreaAnell(64);
        RectTransform rtAnell = CreaCapa("Linterna_Anell");
        rtAnell.anchorMin = rtAnell.anchorMax = Vector2.zero;
        rtAnell.pivot = new Vector2(0.5f, 0.5f);
        anell = rtAnell.gameObject.AddComponent<RawImage>();
        anell.texture = texAnell;
        anell.raycastTarget = false;

        posLlum = PosRatoli();
        properaBaixada = Time.unscaledTime + Random.Range(pausaMin, pausaMax);
    }

    void Start()
    {
        Button[] botons = GetComponentsInChildren<Button>(true);
        int trobats = 0;
        string falten = "";
        foreach (string nom in nomsBotons)
        {
            bool hi_es = false;
            foreach (Button b in botons)
            {
                if (b.name != nom) continue;
                hi_es = true;
                break;
            }

            if (hi_es) trobats++;
            else falten += nom + " ";
        }

        Debug.Log("[FlashlightMenu] listo: " + trobats + " botones");
        if (falten != "")
            Debug.LogWarning("[FlashlightMenu] no trobo: " + falten);
    }

    void BuscaOpcions()
    {
        foreach (CanvasGroup g in FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (g.name == nomOpcions) { grupOpcions = g; return; }
    }

    void OnEnable()
    {
        MostraCapes(true);
        if (morta)
        {
            apagada = 1f;
            return;
        }
        apagada = encesaInicial ? 1f : 0f;
        rutinaFallades = StartCoroutine(Fallades());
    }

    void OnDisable()
    {
        apagada = 0f;
        MostraCapes(false);
        Cursor.visible = true;
    }

    void MostraCapes(bool si)
    {
        if (foscorImg != null) foscorImg.gameObject.SetActive(si);
        if (vel != null) vel.gameObject.SetActive(si);
        if (apagadaImg != null) apagadaImg.gameObject.SetActive(si);
        if (anell != null) anell.gameObject.SetActive(si && mostrarAnell);
        if (feix != null) feix.gameObject.SetActive(si);
        if (imgModel != null) imgModel.gameObject.SetActive(si && camModel != null);
        if (camModel != null) camModel.enabled = si;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        Vector2 ratoli = PosRatoli();

        posLlum = Vector2.Lerp(posLlum, ratoli, 1f - Mathf.Exp(-suavitat * dt));

        float escala = canvas.scaleFactor;
        float tremolor = 1f + (Mathf.PerlinNoise(t * 1.3f, 5.1f) - 0.5f) * 0.02f;
        if (grupOpcions == null) BuscaOpcions();
        modeOpcions = grupOpcions != null && grupOpcions.gameObject.activeInHierarchy ? grupOpcions.alpha : 0f;
        float diam = Mathf.Lerp(diametre, diametreOpcions, modeOpcions);
        float fosc = Mathf.Lerp(foscor, foscorOpcions, modeOpcions);

        float midaPx = diam / 0.9f * escala * tremolor;

        foscorImg.uvRect = new Rect(
            0.5f - posLlum.x / midaPx,
            0.5f - posLlum.y / midaPx,
            Screen.width / midaPx,
            Screen.height / midaPx);

        Color c = colorFoscor;
        c.a = fosc;
        foscorImg.color = c;

        if (Mathf.Abs(fosc - foscorInvers) > 0.01f) RefaInvers(fosc);
        apagadaImg.uvRect = foscorImg.uvRect;
        c.a = apagada;
        apagadaImg.color = c;

        ActualitzaLlanterna(escala, diam);

        float fos = fosa != null ? fosa.color.a : 0f;
        float alfaVel = Mathf.Max(Parpelleig(t) + apagada * 0.15f, fos);
        vel.color = new Color(0f, 0f, 0f, alfaVel);

        anell.gameObject.SetActive(mostrarAnell && fos < 0.01f);
        Cursor.visible = !mostrarAnell;
        if (mostrarAnell)
        {
            anell.rectTransform.sizeDelta = new Vector2(midaAnell, midaAnell);
            anell.rectTransform.anchoredPosition = ratoli / escala;
        }
    }

    float Parpelleig(float t)
    {
        float f = Mathf.PerlinNoise(t * 3f, 0.37f) * parpelleig;

        if (t >= properaBaixada)
        {
            finalBaixada = t + Random.Range(0.05f, 0.12f);
            properaBaixada = t + Random.Range(pausaMin, pausaMax);
        }
        if (t < finalBaixada)
            f += parpelleig * 2f;

        return Mathf.Clamp01(f);
    }

    void ActualitzaLlanterna(float escala, float diam)
    {
        Vector2 origenUI = posicioLlanterna;

        if (camModel != null)
        {
            imgModel.rectTransform.anchoredPosition = posicioLlanterna;
            imgModel.rectTransform.sizeDelta = new Vector2(midaLlanterna, midaLlanterna);
            imgModel.color = new Color(brillModel, brillModel, brillModel, 1f - modeOpcions);

            Vector2 cap0 = posLlum - posicioLlanterna * escala;
            Vector2 dir = cap0.sqrMagnitude > 1f ? cap0.normalized : Vector2.up;
            Vector3 eix = eixLlum.sqrMagnitude > 0.0001f ? eixLlum.normalized : Vector3.up;
            Vector3 objectiu = new Vector3(dir.x, dir.y, profunditat).normalized;
            pivotModel.rotation = Quaternion.FromToRotation(eix, objectiu);

            Vector3 punta = pivotModel.position + pivotModel.rotation * (eix * migLlarg);
            Vector3 vp = camModel.WorldToViewportPoint(punta);
            origenUI = posicioLlanterna + new Vector2(vp.x - 0.5f, vp.y - 0.5f) * midaLlanterna;
        }

        Vector2 cap = posLlum - origenUI * escala;
        feix.rectTransform.anchoredPosition = origenUI;
        feix.rectTransform.sizeDelta = new Vector2(cap.magnitude / escala, diam * 0.9f);
        feix.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(cap.y, cap.x) * Mathf.Rad2Deg);
        feix.color = new Color(1f, 1f, 1f, intensitatFeix * (1f - apagada) * (1f - modeOpcions));
    }

    void PreparaModel()
    {
        GameObject go = GameObject.Find(nomModel);
        if (go == null)
        {
            imgModel.gameObject.SetActive(false);
            return;
        }

        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0)
        {
            imgModel.gameObject.SetActive(false);
            return;
        }
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);

        pivotModel = new GameObject("MenuLinterna_Pivot").transform;
        pivotModel.position = new Vector3(0f, -500f, 0f);
        Vector3 desp = go.transform.position - b.center;
        go.transform.SetParent(pivotModel, true);
        go.transform.position = pivotModel.position + desp;

        foreach (Transform tr in go.GetComponentsInChildren<Transform>(true))
            tr.gameObject.layer = capaModel;

        Vector3 e = eixLlum.sqrMagnitude > 0.0001f ? eixLlum.normalized : Vector3.up;
        migLlarg = Mathf.Abs(e.x) * b.extents.x + Mathf.Abs(e.y) * b.extents.y + Mathf.Abs(e.z) * b.extents.z;

        float radi = Mathf.Max(b.extents.magnitude, 0.01f);
        camModel = new GameObject("MenuLinterna_Camera").AddComponent<Camera>();
        camModel.clearFlags = CameraClearFlags.SolidColor;
        camModel.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camModel.cullingMask = 1 << capaModel;
        camModel.fieldOfView = 30f;
        float distCam = radi / Mathf.Sin(15f * Mathf.Deg2Rad) * 1.05f;
        camModel.transform.position = pivotModel.position + new Vector3(0f, 0f, -distCam);
        camModel.transform.rotation = Quaternion.identity;
        camModel.nearClipPlane = Mathf.Max(0.001f, distCam - radi * 2f);
        camModel.farClipPlane = distCam + radi * 2f;

        rtModel = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
        camModel.targetTexture = rtModel;
        imgModel.texture = rtModel;
    }

    Texture2D CreaFeix(int llarg, int ample)
    {
        Texture2D tex = new Texture2D(llarg, ample, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[llarg * ample];
        for (int y = 0; y < ample; y++)
        {
            for (int x = 0; x < llarg; x++)
            {
                float u = (x + 0.5f) / llarg;
                float v = Mathf.Abs((y + 0.5f) / ample - 0.5f) * 2f;
                float meitatAmple = Mathf.Lerp(0.15f, 1f, u);
                float traves = 1f - Mathf.SmoothStep(0f, 1f, v / meitatAmple);
                float alLlarg = Mathf.SmoothStep(0f, 1f, u / 0.08f) * Mathf.Lerp(1f, 0.6f, u)
                              * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, u)));
                float a = Mathf.Clamp01(traves * alLlarg);
                px[y * llarg + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    System.Collections.IEnumerator Encesa()
    {
        apagada = 1f;
        yield return new WaitForSecondsRealtime(esperaEncesa);

        float[] trams = { 0.06f, 0.12f, 0.05f, 0.25f, 0.1f, 0.08f };
        for (int i = 0; i < trams.Length; i++)
        {
            apagada = i % 2 == 0 ? 0f : 1f;
            yield return new WaitForSecondsRealtime(trams[i] * Random.Range(0.8f, 1.3f));
        }
        apagada = 0f;
    }

    public System.Collections.IEnumerator Apaga()
    {
        morta = true;
        if (rutinaFallades != null) StopCoroutine(rutinaFallades);
        rutinaFallades = null;

        float[] trams = { 0.07f, 0.05f, 0.16f, 0.06f, 0.09f, 0.04f, 0.28f, 0.03f };
        for (int i = 0; i < trams.Length; i++)
        {
            apagada = i % 2 == 0 ? 1f : Random.Range(0f, 0.3f);
            yield return new WaitForSecondsRealtime(trams[i] * Random.Range(0.8f, 1.3f));
        }
        apagada = 1f;
    }

    System.Collections.IEnumerator Fallades()
    {
        if (encesaInicial)
            yield return Encesa();

        while (true)
        {
            yield return new WaitForSecondsRealtime(Random.Range(falladaMin, falladaMax));
            if (!fallades || modeOpcions > 0.5f) continue;

            int talls = Random.Range(2, 5);
            for (int i = 0; i < talls; i++)
            {
                apagada = forcaFallada * Random.Range(0.75f, 1f);
                yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.15f));
                apagada = 0f;
                yield return new WaitForSecondsRealtime(Random.Range(0.05f, 0.25f));
            }

            if (Random.value < 0.3f)
            {
                apagada = forcaFallada;
                yield return new WaitForSecondsRealtime(Random.Range(0.4f, 0.9f));
                apagada = 0f;
            }
        }
    }

    Vector2 PosRatoli()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
            return Mouse.current.position.ReadValue();
        return new Vector2(Screen.width, Screen.height) * 0.5f;
#else
        return Input.mousePosition;
#endif
    }

    RectTransform CreaCapa(string nom)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.layer = gameObject.layer;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.SetAsLastSibling();
        return rt;
    }

    Texture2D CreaForat(int mida)
    {
        Texture2D tex = new Texture2D(mida, mida, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[mida * mida];
        float meitat = mida * 0.5f;
        for (int y = 0; y < mida; y++)
        {
            for (int x = 0; x < mida; x++)
            {
                float dx = x + 0.5f - meitat;
                float dy = y + 0.5f - meitat;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / meitat;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(voraSuau * 0.9f, 0.9f, d));
                px[y * mida + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        pxForat = px;
        return tex;
    }

    Texture2D ForatDesDeCookie(Texture cookie, int mida)
    {
        RenderTexture rt = RenderTexture.GetTemporary(mida, mida, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(cookie, rt);
        RenderTexture abans = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(mida, mida, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, mida, mida), 0, 0);
        tex.Apply();
        RenderTexture.active = abans;
        RenderTexture.ReleaseTemporary(rt);

        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = tex.GetPixels32();

        int maxColor = 0;
        foreach (Color32 c in px)
            maxColor = Mathf.Max(maxColor, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
        bool usarAlfa = maxColor < 5;

        float meitat = mida * 0.5f;
        for (int y = 0; y < mida; y++)
        {
            for (int x = 0; x < mida; x++)
            {
                int i = y * mida + x;
                Color32 c = px[i];
                float llum = usarAlfa ? c.a / 255f : Mathf.Max(c.r, Mathf.Max(c.g, c.b)) / 255f;
                llum = Mathf.Clamp01(llum * guanyCookie);

                float dx = x + 0.5f - meitat;
                float dy = y + 0.5f - meitat;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / meitat;
                float vora = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 0.98f, d));

                float a = Mathf.Max(1f - llum, vora);
                px[i] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        pxForat = px;
        return tex;
    }

    void RefaInvers(float fosc)
    {
        foscorInvers = fosc;
        if (pxForat == null) return;

        int mida = (int)Mathf.Sqrt(pxForat.Length);
        if (texForatInvers == null)
        {
            texForatInvers = new Texture2D(mida, mida, TextureFormat.RGBA32, false);
            texForatInvers.wrapMode = TextureWrapMode.Clamp;
            texForatInvers.filterMode = FilterMode.Bilinear;
            if (apagadaImg != null) apagadaImg.texture = texForatInvers;
        }

        Color32[] inv = new Color32[pxForat.Length];
        for (int i = 0; i < pxForat.Length; i++)
        {
            float h = pxForat[i].a / 255f;
            float x = fosc * (1f - h) / Mathf.Max(1f - fosc * h, 0.0001f);
            inv[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(x) * 255f));
        }
        texForatInvers.SetPixels32(inv);
        texForatInvers.Apply(false, false);
    }

    Texture2D CreaAnell(int mida)
    {
        Texture2D tex = new Texture2D(mida, mida, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color32[] px = new Color32[mida * mida];
        float meitat = mida * 0.5f;
        float radi = meitat - 4f;
        float gruix = 5f;
        for (int y = 0; y < mida; y++)
        {
            for (int x = 0; x < mida; x++)
            {
                float dx = x + 0.5f - meitat;
                float dy = y + 0.5f - meitat;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(gruix * 0.5f - Mathf.Abs(d - radi) + 0.5f);
                a = Mathf.Max(a, Mathf.Clamp01(4.5f - d + 0.5f));
                px[y * mida + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    void OnDestroy()
    {
        Cursor.visible = true;
        if (texForat != null) Destroy(texForat);
        if (texForatInvers != null) Destroy(texForatInvers);
        if (texAnell != null) Destroy(texAnell);
        if (texFeix != null) Destroy(texFeix);
        if (camModel != null) camModel.targetTexture = null;
        if (rtModel != null) { rtModel.Release(); Destroy(rtModel); }
    }
}