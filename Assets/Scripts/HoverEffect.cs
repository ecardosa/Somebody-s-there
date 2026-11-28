
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class HoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover Line")]
    public GameObject hoverLine;

    [Header("Animation")]
    public float animationDuration = 0.2f;
    public float textMoveAmount = 8f;

    [Header("Text Colors")]
    public Color normalColor = new Color(0.91f, 0.87f, 0.82f);
    public Color hoverColor = new Color(0.85f, 0.63f, 0.47f);

    private RectTransform lineRect;
    private RectTransform textRect;
    private TMP_Text buttonText;

    private Vector2 originalTextPosition;
    private Coroutine currentAnimation;

    private bool isHovering = false;

    void Start()
    {
        // Find button text
        buttonText = GetComponentInChildren<TMP_Text>();

        if (buttonText != null)
        {
            textRect = buttonText.GetComponent<RectTransform>();
            originalTextPosition = textRect.anchoredPosition;
            buttonText.color = normalColor;
        }

        // Prepare hover line
        if (hoverLine != null)
        {
            hoverLine.SetActive(true);

            lineRect = hoverLine.GetComponent<RectTransform>();

            lineRect.localScale = new Vector3(1f, 0f, 1f);

            // The line must not block mouse interaction
            UnityEngine.UI.Image lineImage =
                hoverLine.GetComponent<UnityEngine.UI.Image>();

            if (lineImage != null)
                lineImage.raycastTarget = false;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        PlayAnimation();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        PlayAnimation();
    }

    void PlayAnimation()
    {
        if (currentAnimation != null)
            StopCoroutine(currentAnimation);

        currentAnimation = StartCoroutine(AnimateHover());
    }

    IEnumerator AnimateHover()
    {
        float elapsed = 0f;

        float startLine = lineRect != null
            ? lineRect.localScale.y : 0f;

        float targetLine = isHovering ? 1f : 0f;

        Vector2 startPosition = textRect != null
            ? textRect.anchoredPosition : Vector2.zero;

        Vector2 targetPosition = originalTextPosition +
            (isHovering
                ? new Vector2(textMoveAmount, 0f)
                : Vector2.zero);

        Color startColor = buttonText != null
            ? buttonText.color : normalColor;

        Color targetColor = isHovering
            ? hoverColor : normalColor;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / animationDuration
            );

            // Smooth animation
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            if (lineRect != null)
            {
                lineRect.localScale = new Vector3(
                    1f,
                    Mathf.Lerp(startLine, targetLine, smoothT),
                    1f
                );
            }

            if (textRect != null)
            {
                textRect.anchoredPosition = Vector2.Lerp(
                    startPosition,
                    targetPosition,
                    smoothT
                );
            }

            if (buttonText != null)
            {
                buttonText.color = Color.Lerp(
                    startColor,
                    targetColor,
                    smoothT
                );
            }

            yield return null;
        }

        if (lineRect != null)
        {
            lineRect.localScale = new Vector3(
                1f, targetLine, 1f
            );
        }

        if (textRect != null)
            textRect.anchoredPosition = targetPosition;

        if (buttonText != null)
            buttonText.color = targetColor;

        currentAnimation = null;
    }
}
