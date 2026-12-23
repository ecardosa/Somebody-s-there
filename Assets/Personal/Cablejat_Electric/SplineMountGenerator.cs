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
    [SerializeField] private MeshCollider surfaceCollider;

    [Header("Surface Detection")]
    [SerializeField] private float surfaceDetectionDistance = 0.15f;
    [SerializeField] private int surfaceRayCount = 16;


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

            if (TryGetSurfaceNormal((Vector3)position, forward, out Vector3 surfaceNormal))
            {
                Vector3 surfaceUp = Vector3.ProjectOnPlane(
                    surfaceNormal, forward
                ).normalized;

                if (surfaceUp.sqrMagnitude > 0.001f)
                    splineUp = surfaceUp;
            }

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

    private Vector3 SnapNormal(Vector3 normal)
    {
        float x = Mathf.Abs(normal.x);
        float y = Mathf.Abs(normal.y);
        float z = Mathf.Abs(normal.z);

        if (x >= y && x >= z)
            return new Vector3(Mathf.Sign(normal.x), 0f, 0f);

        if (y >= x && y >= z)
            return new Vector3(0f, Mathf.Sign(normal.y), 0f);

        return new Vector3(0f, 0f, Mathf.Sign(normal.z));
    }

    private bool TryGetSurfaceNormal(
    Vector3 position,
    Vector3 forward,
    out Vector3 surfaceNormal)
    {
        surfaceNormal = Vector3.zero;

        if (surfaceCollider == null)
            return false;

        Vector3 reference = Mathf.Abs(
            Vector3.Dot(forward, Vector3.up)
        ) > 0.99f ? Vector3.right : Vector3.up;

        Vector3 radialDirection = Vector3.ProjectOnPlane(
            reference, forward
        ).normalized;

        float closestDistance = surfaceDetectionDistance;
        bool found = false;

        int rayCount = Mathf.Max(4, surfaceRayCount);

        for (int i = 0; i < rayCount; i++)
        {
            float angle = 360f * i / rayCount;

            Vector3 direction =
                Quaternion.AngleAxis(angle, forward) *
                radialDirection;

            Ray ray = new Ray(position, direction);

            if (surfaceCollider.Raycast(
                ray, out RaycastHit hit,
                surfaceDetectionDistance))
            {
                if (hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                    surfaceNormal = SnapNormal(hit.normal);
                    found = true;
                }
            }
        }
        if (found)
        {
            Debug.DrawRay(
                position,
                surfaceNormal * 0.15f,
                Color.green,
                60f
            );
        }
        else
        {
            Debug.DrawRay(
                position,
                Vector3.up * 0.15f,
                Color.red,
                60f
            );
        }


        return found;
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