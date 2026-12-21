using System.Collections;
using UnityEngine;

public class FluorescentFlicker : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light[] lights;
    [SerializeField] private Renderer fluorescentRenderer;
    [SerializeField] private Material materialOn;
    [SerializeField] private Material materialOff;

    [Header("Flicker Settings")]
    [SerializeField] private Vector2 stableTime = new Vector2(3f, 10f);
    [SerializeField] private Vector2 flickerTime = new Vector2(0.05f, 0.2f);
    [SerializeField] private Vector2Int flickerCount = new Vector2Int(2, 5);

    private Material[] materialsOn;
    private Material[] materialsOff;

    private void Awake()
    {
        materialsOn = fluorescentRenderer.sharedMaterials;
        materialsOff = (Material[])materialsOn.Clone();

        for (int i = 0; i < materialsOn.Length; i++)
        {
            if (materialsOn[i] == materialOn)
                materialsOff[i] = materialOff;
        }
    }

    private void OnEnable()
    {
        SetLightState(true);
        StartCoroutine(FlickerRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator FlickerRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(stableTime.x, stableTime.y)
            );

            int count = Random.Range(
                flickerCount.x, flickerCount.y + 1
            );

            for (int i = 0; i < count; i++)
            {
                SetLightState(false);

                yield return new WaitForSeconds(
                    Random.Range(flickerTime.x, flickerTime.y)
                );

                SetLightState(true);

                yield return new WaitForSeconds(
                    Random.Range(flickerTime.x, flickerTime.y)
                );
            }
        }
    }

    private void SetLightState(bool state)
    {
        foreach (Light light in lights)
        {
            if (light != null)
                light.enabled = state;
        }

        fluorescentRenderer.sharedMaterials =
            state ? materialsOn : materialsOff;
    }
}