using UnityEngine;
using UnityEngine.Events;

public class EmergencyDoorPuzzle : MonoBehaviour
{
    [System.Serializable]
    public class ValveIndicator
    {
        public ValveController valve;
        public Renderer lampRenderer;
        public Light pointLight;
    }

    [Header("Valves and Indicators")]
    [SerializeField] private ValveIndicator[] indicators;

    [Header("Materials")]
    [SerializeField] private Material redMaterial;
    [SerializeField] private Material greenMaterial;

    [Header("Light Colors")]
    [SerializeField] private Color redColor = Color.red;
    [SerializeField] private Color greenColor = Color.green;

    [Header("Events")]
    public UnityEvent onPuzzleCompleted;

    private bool isCompleted;

    public bool IsCompleted => isCompleted;

    private void Start()
    {
        foreach (ValveIndicator indicator in indicators)
        {
            indicator.valve.onValveCompleted.AddListener(
                RefreshPuzzle
            );
        }

        RefreshPuzzle();
    }

    private void RefreshPuzzle()
    {
        bool allCompleted = indicators.Length > 0;

        foreach (ValveIndicator indicator in indicators)
        {
            bool activated = indicator.valve.IsCompleted;

            indicator.lampRenderer.sharedMaterial = activated
                ? greenMaterial
                : redMaterial;

            indicator.pointLight.color = activated
                ? greenColor
                : redColor;

            if (!activated)
                allCompleted = false;
        }

        if (allCompleted && !isCompleted)
        {
            isCompleted = true;
            onPuzzleCompleted?.Invoke();
        }
    }

    private void OnDestroy()
    {
        foreach (ValveIndicator indicator in indicators)
        {
            if (indicator.valve != null)
            {
                indicator.valve.onValveCompleted.RemoveListener(
                    RefreshPuzzle
                );
            }
        }
    }
}