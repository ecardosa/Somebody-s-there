using UnityEngine;
using UnityEditor;

public class PipeSetupEditor : EditorWindow
{
    [MenuItem("Tools/Pipe Builder/Setup Straight Pipe")]
    private static void OpenWindow()
    {
        GetWindow<PipeSetupEditor>("Pipe Setup");
    }

    private void OnGUI()
    {
        GUILayout.Label(
            "Straight Pipe Setup",
            EditorStyles.boldLabel
        );

        EditorGUILayout.HelpBox(
            "Select the root object of a straight pipe.",
            MessageType.Info
        );

        if (GUILayout.Button("Generate Snap Points"))
        {
            GenerateSnapPoints();
        }
    }

    private void GenerateSnapPoints()
    {
        GameObject root = Selection.activeGameObject;

        if (root == null)
        {
            Debug.LogWarning("Select a pipe first.");
            return;
        }

        MeshFilter meshFilter =
            root.GetComponentInChildren<MeshFilter>();

        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogWarning("No mesh found.");
            return;
        }

        Bounds bounds = meshFilter.sharedMesh.bounds;

        Vector3 size = bounds.size;
        Vector3 axis;

        if (size.x >= size.y && size.x >= size.z)
            axis = Vector3.right;
        else if (size.y >= size.z)
            axis = Vector3.up;
        else
            axis = Vector3.forward;

        float halfLength = Vector3.Dot(
            bounds.extents, axis
        );

        Vector3 localA =
            bounds.center + axis * halfLength;

        Vector3 localB =
            bounds.center - axis * halfLength;

        Vector3 worldA =
            meshFilter.transform.TransformPoint(localA);

        Vector3 worldB =
            meshFilter.transform.TransformPoint(localB);

        Vector3 worldDirection =
            (worldA - worldB).normalized;

        CreateSnap(root.transform, "Snap_A",
            worldA, worldDirection);

        CreateSnap(root.transform, "Snap_B",
            worldB, -worldDirection);

        Debug.Log(
            "Snap points generated. Pipe length: " +
            Vector3.Distance(worldA, worldB).ToString("F4") +
            " m"
        );
    }

    private void CreateSnap(
        Transform parent,
        string snapName,
        Vector3 position,
        Vector3 direction)
    {
        Transform snap = parent.Find(snapName);

        if (snap == null)
        {
            GameObject snapObject = new GameObject(snapName);

            Undo.RegisterCreatedObjectUndo(
                snapObject, "Create Pipe Snap"
            );

            Undo.SetTransformParent(
                snapObject.transform,
                parent,
                "Parent Pipe Snap"
            );

            snap = snapObject.transform;
        }

        Undo.RecordObject(snap, "Configure Pipe Snap");

        Vector3 up =
            Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.99f
            ? Vector3.forward
            : Vector3.up;

        snap.SetPositionAndRotation(
            position,
            Quaternion.LookRotation(direction, up)
        );

        snap.localScale = Vector3.one;

        if (snap.GetComponent<PipeConnection>() == null)
        {
            Undo.AddComponent<PipeConnection>(snap.gameObject);
        }

        PrefabUtility.RecordPrefabInstancePropertyModifications(snap);
        EditorUtility.SetDirty(snap);
    }
}