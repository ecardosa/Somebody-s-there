
using UnityEngine;
using UnityEngine.UI;

public class CinematicSpotlight : MonoBehaviour
{
    [Header("Overlay")]
    public RawImage overlay;

    [Header("Spotlight Position")]
    [Range(0f, 1f)]
    public float centerX = 0.62f;

    [Range(0f, 1f)]
    public float centerY = 0.48f;

    [Header("Spotlight Size")]
    public float radiusX = 0.22f;
    public float radiusY = 0.28f;

    [Header("Darkness")]
    [Range(0f, 1f)]
    public float innerDarkness = 0.10f;

    [Range(0f, 1f)]
    public float outerDarkness = 0.78f;

    [Header("Movement")]
    public float movementSpeed = 0.35f;
    public float movementAmount = 0.012f;

    private Texture2D texture;

    private const int textureWidth = 320;
    private const int textureHeight = 180;

    private Color[] pixels;

    private float updateTimer;

    void Start()
    {
        if (overlay == null)
            overlay = GetComponent<RawImage>();

        CreateTexture();
    }

    void Update()
    {
        if (texture == null)
            return;

        updateTimer += Time.deltaTime;

        // Update the spotlight 20 times per second
        if (updateTimer < 0.05f)
            return;

        updateTimer = 0f;

        // Slow and subtle movement
        float movementX =
            Mathf.Sin(Time.time * movementSpeed)
            * movementAmount;

        float movementY =
            Mathf.Cos(Time.time * movementSpeed * 0.7f)
            * movementAmount * 0.6f;

        Vector2 center = new Vector2(
            centerX + movementX,
            centerY + movementY
        );

        UpdateSpotlight(center);
    }

    void CreateTexture()
    {
        texture = new Texture2D(
            textureWidth,
            textureHeight,
            TextureFormat.RGBA32,
            false
        );

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        pixels = new Color[
            textureWidth * textureHeight
        ];

        if (overlay != null)
        {
            overlay.texture = texture;
            overlay.color = Color.white;
            overlay.raycastTarget = false;
        }

        UpdateSpotlight(
            new Vector2(centerX, centerY)
        );
    }

    void UpdateSpotlight(Vector2 center)
    {
        for (int y = 0; y < textureHeight; y++)
        {
            for (int x = 0; x < textureWidth; x++)
            {
                float u = (float)x / textureWidth;
                float v = (float)y / textureHeight;

                // Elliptical spotlight
                float dx = (u - center.x) / radiusX;
                float dy = (v - center.y) / radiusY;

                float distance = Mathf.Sqrt(
                    dx * dx + dy * dy
                );

                // Soft transition between light and darkness
                float darkness = Mathf.SmoothStep(
                    innerDarkness,
                    outerDarkness,
                    Mathf.InverseLerp(
                        0.70f, 1.30f, distance
                    )
                );

                Color darkColor = new Color(
                    0.015f,
                    0.020f,
                    0.035f,
                    darkness
                );

                pixels[y * textureWidth + x] = darkColor;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);
    }

    void OnDestroy()
    {
        if (texture != null)
            Destroy(texture);
    }
}
