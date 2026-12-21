using UnityEngine;
using UnityEngine.Splines;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SplineMountGenerator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SplineContainer splineContainer;
    [SerializeField] private GameObject mountPrefab;
    [SerializeField] private Transform[] exclusionRoots;

    [Header("Distribution")]
    [SerializeField] private float spacing = 0.5f;
    [SerializeField]
    private Vector3 positionOffset =
        new Vector3(0f, -0.015f, 0f);

    [Header("Exclusion")]
    [SerializeField] private float exclusionMargin = 0.05f;

    private const string GeneratedName = "Generated_Mounts";

#if UNITY_EDITOR

    [ContextMenu("Generate Mounts")]
    public void GenerateMounts()
    {
        if (splineContainer == null || mountPrefab == null)
            return;

        ClearMounts();

        GameObject generated = new GameObject(GeneratedName);
        generated.transform.SetParent(transform, false);

        Undo.RegisterCreatedObjectUndo(
            generated, "Generate Cable Mounts"
        );

        float length = splineContainer.CalculateLength();

        if (length <= 0f)
            return;

        float distanceStep = Mathf.Max(0.01f, spacing);

        for (float distance = 0f;
             distance <= length;
             distance += distanceStep)
        {
            float t = SplineUtility.GetNormalizedInterpolation(
                splineContainer.Spline,
                distance,
                PathIndexUnit.Distance
            );

            if (!splineContainer.Evaluate(
                t, out var position,
                out var tangent, out var up))
                continue;

            Vector3 forward = ((Vector3)tangent).normalized;
            Vector3 splineUp = ((Vector3)up).normalized;

            if (forward.sqrMagnitude < 0.001f)
                continue;

            Quaternion splineRotation =
                Quaternion.LookRotation(forward, splineUp);

            Vector3 mountPosition =
                (Vector3)position +
                splineRotation * positionOffset;

            if (IsExcluded(mountPosition))
                continue;

            Quaternion mountRotation =
                splineRotation *
                Quaternion.Euler(90f, 0f, 0f);

            GameObject mount = (GameObject)
                PrefabUtility.InstantiatePrefab(
                    mountPrefab, generated.transform
                );

            mount.transform.SetPositionAndRotation(
                mountPosition, mountRotation
            );
        }
    }

    private bool IsExcluded(Vector3 position)
    {
        foreach (Transform root in exclusionRoots)
        {
            if (root == null)
                continue;

            foreach (MeshRenderer renderer in
                root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Bounds bounds = renderer.bounds;

                bounds.Expand(exclusionMargin * 2f);

                if (bounds.Contains(position))
                    return true;
            }
        }

        return false;
    }

    [ContextMenu("Clear Mounts")]
    public void ClearMounts()
    {
        Transform generated = transform.Find(GeneratedName);

        if (generated != null)
            Undo.DestroyObjectImmediate(generated.gameObject);
    }

#endif
}