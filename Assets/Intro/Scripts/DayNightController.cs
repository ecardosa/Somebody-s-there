using UnityEngine;

public class DayNightController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light directionalLight;

    [Header("Night Skybox Settings")]
    [SerializeField] private float nightExposure = 0.05f;
    [SerializeField]
    private Color nightTint =
        new Color(0.44f, 0.52f, 0.71f);

    [Header("Night Lighting Settings")]
    [SerializeField] private float nightLightIntensity = 0f;
    [SerializeField] private float nightAmbientIntensity = 0f;
    [SerializeField] private float nightReflectionIntensity = 0.05f;
    [SerializeField]
    private Color nightLightColor =
    new Color(0.65f, 0.75f, 1f);

    [SerializeField]
    private Vector3 nightLightRotation =
        new Vector3(45f, -130f, 0f);

    [Header("Lights")]
    [SerializeField] private Light[] lightsToDisable;
    [SerializeField] private Light[] lightsToEnable;

    [Header("Headlight Emission")]
    [SerializeField] private Renderer carRenderer;
    [SerializeField] private int headlightMaterialIndex = 5;
    [SerializeField]
    private Color headlightColor =
        new Color(1f, 0.96f, 0.88f);
    [SerializeField] private float headlightIntensity = 3f;

    private Material headlightMaterial;

    private Material skyboxMaterial;
    private bool isNight = false;
    public bool IsNight => isNight;

    private void Awake()
    {
        skyboxMaterial = new Material(RenderSettings.skybox);
        RenderSettings.skybox = skyboxMaterial;
        headlightMaterial = carRenderer.materials[headlightMaterialIndex];

        headlightMaterial.EnableKeyword("_EMISSION");

        headlightMaterial.SetColor(
            "_EmissionColor", Color.black
        );
    }

    public void SetNight()
    {
        if (isNight)
            return;

        isNight = true;

        // Modifiquem el Skybox.
        skyboxMaterial.SetFloat("_Exposure", nightExposure);
        skyboxMaterial.SetColor("_Tint", nightTint);

        // Modifiquem la llum principal.
        directionalLight.intensity = nightLightIntensity;
        directionalLight.color = nightLightColor;

        directionalLight.transform.rotation =
            Quaternion.Euler(nightLightRotation);

        // Reduïm la il·luminació ambiental.
        RenderSettings.ambientIntensity = nightAmbientIntensity;
        RenderSettings.reflectionIntensity = nightReflectionIntensity;

        // Apaguem les llums diürnes.
        foreach (Light light in lightsToDisable)
        {
            light.enabled = false;
        }

        // Encenem les llums nocturnes.
        foreach (Light light in lightsToEnable)
        {
            light.enabled = true;
        }

        // Activem l'emissió dels fars.
        headlightMaterial.SetColor(
            "_EmissionColor",
            headlightColor * headlightIntensity
        );

        DynamicGI.UpdateEnvironment();
    }
}