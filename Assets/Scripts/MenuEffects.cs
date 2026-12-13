using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MenuEffects : MonoBehaviour
{
    [Header("Títol")]
    public TMP_Text titleText;
    public bool flicker = true;
    public float flickerDelay = 0.9f;
    public float flickerDuration = 0.2f;

    [Header("Botons")]
    public float hoverDuration = 0.2f;
    public float textMoveAmount = 8f;

    Color titleOriginalColor;
    List<ButtonHover> buttons = new List<ButtonHover>();

    CanvasGroup optionsGroup;
    GameObject subtitleGO;
    bool menuTextsVisible = true;

    void Start()
    {
        if (titleText == null)
        {
            GameObject title = GameObject.Find("Title");
            if (title != null)
                titleText = title.GetComponent<TMP_Text>();
        }

        if (titleText != null)
        {
            titleOriginalColor = titleText.color;
            if (flicker)
                StartCoroutine(FlickerOnce());
        }


        GameObject optionsPanel = GameObject.Find("OptionsPanel");
        if (optionsPanel != null)
            optionsGroup = optionsPanel.GetComponent<CanvasGroup>();
        subtitleGO = GameObject.Find("Subtitle");

        Transform buttonsParent = transform.Find("Buttons");
        if (buttonsParent == null)
        {
            GameObject found = GameObject.Find("Buttons");
            if (found != null) buttonsParent = found.transform;
        }

        if (buttonsParent != null)
        {
            foreach (Transform child in buttonsParent)
                WireButton(child.gameObject);
        }


        GameObject backButton = GameObject.Find("BackButton");
        if (backButton != null)
            WireButton(backButton);

        if (buttons.Count > 0)
            Debug.Log("[MenuEffects] hover listo: " + buttons.Count + " botones");
        else
            Debug.LogWarning("[MenuEffects] no he trobat cap botó: revisa que estigui al Canvas");


        DeselectButtons();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    void Update()
    {

        if (optionsGroup == null) return;

        bool show = optionsGroup.alpha < 0.5f;
        if (show == menuTextsVisible) return;
        menuTextsVisible = show;

        if (subtitleGO != null) subtitleGO.SetActive(show);
    }

    void WireButton(GameObject buttonGO)
    {
        TMP_Text text = buttonGO.GetComponentInChildren<TMP_Text>();
        if (text == null) return;

        Transform line = buttonGO.transform.Find("HoverLine");
        ButtonHover hover = new ButtonHover(this, buttonGO, text, line);
        buttons.Add(hover);

        AddHoverTrigger(buttonGO, hover);
        Button btn = buttonGO.GetComponent<Button>();
        if (btn != null)
        {
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
        }
    }

    void DeselectButtons()
    {
        if (EventSystem.current == null) return;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null) return;

        foreach (ButtonHover hover in buttons)
        {
            if (hover.gameObject == selected)
            {
                EventSystem.current.SetSelectedGameObject(null);
                return;
            }
        }
    }

    void AddHoverTrigger(GameObject button, ButtonHover hover)
    {
        EventTrigger trigger = button.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = button.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry();
        enter.eventID = EventTriggerType.PointerEnter;
        enter.callback.AddListener((data) => hover.OnEnter());
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry();
        exit.eventID = EventTriggerType.PointerExit;
        exit.callback.AddListener((data) => hover.OnExit());
        trigger.triggers.Add(exit);
    }

    IEnumerator FlickerOnce()
    {
        yield return new WaitForSecondsRealtime(flickerDelay);
        yield return FadeTitle(0.1f, flickerDuration * 0.5f);
        yield return FadeTitle(1f, flickerDuration * 0.3f);
        yield return FadeTitle(0.25f, flickerDuration * 0.2f);
        SetTitleAlpha(titleOriginalColor.a);
    }

    IEnumerator FadeTitle(float targetAlpha, float duration)
    {
        float startAlpha = titleText.color.a;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetTitleAlpha(Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration));
            yield return null;
        }

        SetTitleAlpha(targetAlpha);
    }

    void SetTitleAlpha(float alpha)
    {
        if (titleText == null) return;
        Color c = titleText.color;
        c.a = Mathf.Clamp01(alpha);
        titleText.color = c;
    }

    void OnDisable()
    {
        if (titleText != null)
            titleText.color = titleOriginalColor;
    }

    class ButtonHover
    {
        MenuEffects menu;
        TMP_Text text;
        RectTransform textRect;
        RectTransform lineRect;
        Vector2 originalPos;
        Vector2 lineOriginalPos;
        Coroutine anim;
        bool hovering;

        public GameObject gameObject;

        public ButtonHover(MenuEffects menu, GameObject button, TMP_Text text, Transform line)
        {
            this.menu = menu;
            this.gameObject = button;
            this.text = text;
            textRect = text.GetComponent<RectTransform>();
            originalPos = textRect.anchoredPosition;

            if (line != null)
            {
                lineRect = line.GetComponent<RectTransform>();
                AjustaLinia();
                lineRect.localScale = new Vector3(0f, 1f, 1f);
                UnityEngine.UI.Image img = line.GetComponent<UnityEngine.UI.Image>();
                if (img != null) img.raycastTarget = false;
            }
        }
        void AjustaLinia()
        {
            if (lineRect == null || text == null) return;

            text.ForceMeshUpdate();
            Bounds limits = text.textBounds;
            float ample = limits.size.x;
            float esquerra = limits.min.x + originalPos.x;
            if (ample < 10f)
            {
                ample = 140f;
                esquerra = -70f;
            }

            lineRect.sizeDelta = new Vector2(ample, lineRect.sizeDelta.y);
            lineOriginalPos = new Vector2(esquerra, lineRect.anchoredPosition.y);
            if (!hovering)
                lineRect.anchoredPosition = lineOriginalPos;
        }

        public void OnEnter() { hovering = true; AjustaLinia(); Play(); }
        public void OnExit() { hovering = false; Play(); }

        void Play()
        {
            if (anim != null) menu.StopCoroutine(anim);
            anim = menu.StartCoroutine(Animate());
        }

        IEnumerator Animate()
        {
            float startLine = lineRect != null ? lineRect.localScale.x : 0f;
            float targetLine = hovering ? 1f : 0f;
            Vector2 startPos = textRect.anchoredPosition;
            Vector2 targetPos = originalPos + (hovering ? new Vector2(menu.textMoveAmount, 0f) : Vector2.zero);
            Vector2 lineStartPos = lineRect != null ? lineRect.anchoredPosition : Vector2.zero;
            Vector2 lineTargetPos = lineOriginalPos + (hovering ? new Vector2(menu.textMoveAmount, 0f) : Vector2.zero);

            float elapsed = 0f;
            while (elapsed < menu.hoverDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / menu.hoverDuration));

                if (lineRect != null)
                {
                    lineRect.localScale = new Vector3(Mathf.Lerp(startLine, targetLine, t), 1f, 1f);
                    lineRect.anchoredPosition = Vector2.Lerp(lineStartPos, lineTargetPos, t);
                }
                textRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
                yield return null;
            }

            if (lineRect != null)
            {
                lineRect.localScale = new Vector3(targetLine, 1f, 1f);
                lineRect.anchoredPosition = lineTargetPos;
            }
            textRect.anchoredPosition = targetPos;
            anim = null;
        }
    }
}
