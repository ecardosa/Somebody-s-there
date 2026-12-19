using UnityEngine;
using TMPro;

public class GameTitleAnimation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Scale Animation")]
    [SerializeField] private float startScale = 1f;
    [SerializeField] private float endScale = 1.1f;
    [SerializeField] private float animationDuration = 5.5f;

    [Header("Character Spacing")]
    [SerializeField] private float startSpacing = 8f;
    [SerializeField] private float endSpacing = 14f;

    [Header("Flicker")]
    [SerializeField] private bool enableFlicker = true;
    [SerializeField] private float flickerIntervalMin = 0.8f;
    [SerializeField] private float flickerIntervalMax = 2f;
    [SerializeField] private float flickerDuration = 0.08f;
    [SerializeField] private float flickerOpacity = 0.65f;

    private float elapsed;
    private float nextFlicker;
    private float flickerTimer;
    private bool wasVisible;

    private Color originalColor;

    private void Awake()
    {
        originalColor = titleText.color;
    }

    private void Update()
    {
        if (canvasGroup.alpha <= 0f)
        {
            wasVisible = false;
            return;
        }

        if (!wasVisible)
        {
            ResetAnimation();
            wasVisible = true;
        }

        elapsed += Time.unscaledDeltaTime;

        float progress = Mathf.Clamp01(
            elapsed / Mathf.Max(animationDuration, 0.01f));

        float scale = Mathf.Lerp(
            startScale, endScale, progress);

        transform.localScale = Vector3.one * scale;

        titleText.characterSpacing = Mathf.Lerp(
            startSpacing, endSpacing, progress);

        HandleFlicker();
    }

    private void ResetAnimation()
    {
        elapsed = 0f;
        flickerTimer = 0f;

        nextFlicker = Random.Range(
            flickerIntervalMin, flickerIntervalMax);

        transform.localScale = Vector3.one * startScale;
        titleText.characterSpacing = startSpacing;
        titleText.color = originalColor;
    }

    private void HandleFlicker()
    {
        if (!enableFlicker || canvasGroup.alpha < 0.99f)
        {
            titleText.color = originalColor;
            return;
        }

        if (flickerTimer > 0f)
        {
            flickerTimer -= Time.unscaledDeltaTime;

            Color color = originalColor;
            color.a *= flickerOpacity;
            titleText.color = color;

            return;
        }

        titleText.color = originalColor;

        if (elapsed >= nextFlicker)
        {
            flickerTimer = flickerDuration;

            nextFlicker = elapsed + Random.Range(
                flickerIntervalMin, flickerIntervalMax);
        }
    }
}