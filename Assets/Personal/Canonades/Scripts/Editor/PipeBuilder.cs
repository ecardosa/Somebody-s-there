using UnityEngine;
using UnityEditor;

public class PipeBuilder : EditorWindow
{
    private PipeConnection targetConnection;
    private GameObject pipePrefab;

    private int connectionIndex;
    private float rotationOffset;

    [MenuItem("Tools/Pipe Builder/Build Pipes")]
    private static void OpenWindow()
    {
        GetWindow<PipeBuilder>("Pipe Builder");
    }

    private void OnGUI()
    {
        GUILayout.Label("Pipe Builder", EditorStyles.boldLabel);

        EditorGUILayout.Space();

        targetConnection = (PipeConnection)
            EditorGUILayout.ObjectField(
                "Target Connection",
                targetConnection,
                typeof(PipeConnection),
                true
            );

        if (GUILayout.Button("Use Selected Connection"))
        {
            if (Selection.activeGameObject != null)
            {
                targetConnection = Selection.activeGameObject
                    .GetComponent<PipeConnection>();
            }
        }

        EditorGUILayout.Space();

        pipePrefab = (GameObject)
            EditorGUILayout.ObjectField(
                "Pipe Prefab",
                pipePrefab,
                typeof(GameObject),
                false
            );

        if (pipePrefab != null)
        {
            PipeConnection[] connections =
                pipePrefab.GetComponentsInChildren<PipeConnection>();

            if (connections.Length > 0)
            {
                string[] names = new string[connections.Length];

                for (int i = 0; i < connections.Length; i++)
                    names[i] = connections[i].name;

                connectionIndex = Mathf.Clamp(
                    connectionIndex, 0, connections.Length - 1
                );

                connectionIndex = EditorGUILayout.Popup(
                    "Connect Using",
                    connectionIndex,
                    names
                );
            }
        }

        EditorGUILayout.Space();

        rotationOffset = EditorGUILayout.FloatField(
            "Rotation Offset",
            rotationOffset
        );

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("-90°"))
            rotationOffset -= 90f;

        if (GUILayout.Button("Reset"))
            rotationOffset = 0f;

        if (GUILayout.Button("+90°"))
            rotationOffset += 90f;

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        GUI.enabled = targetConnection != null &&
                      pipePrefab != null;

        if (GUILayout.Button("Connect Pipe", GUILayout.Height(35)))
        {
            ConnectPipe();
        }

        GUI.enabled = true;
    }

    private void ConnectPipe()
    {
        PipeConnection[] prefabConnections =
            pipePrefab.GetComponentsInChildren<PipeConnection>();

        if (prefabConnections.Length == 0)
        {
            Debug.LogWarning("Prefab has no connection points.");
            return;
        }

        connectionIndex = Mathf.Clamp(
            connectionIndex, 0, prefabConnections.Length - 1
        );

        GameObject newPipe = (GameObject)
            PrefabUtility.InstantiatePrefab(pipePrefab);

        Undo.RegisterCreatedObjectUndo(
            newPipe, "Connect Pipe"
        );

        Transform target = targetConnection.transform;

        Transform parent = target.parent.parent;

        if (parent != null)
        {
            Undo.SetTransformParent(
                newPipe.transform,
                parent,
                "Parent Pipe"
            );
        }

        newPipe.transform.localScale =
            pipePrefab.transform.localScale;

        PipeConnection[] connections =
            newPipe.GetComponentsInChildren<PipeConnection>();

        Transform source =
            connections[connectionIndex].transform;

        Quaternion desiredRotation =
            Quaternion.LookRotation(
                -target.forward,
                target.up
            );

        desiredRotation =
            Quaternion.AngleAxis(
                rotationOffset,
                target.forward
            ) * desiredRotation;

        Quaternion rotationDifference =
            desiredRotation *
            Quaternion.Inverse(source.rotation);

        newPipe.transform.rotation =
            rotationDifference * newPipe.transform.rotation;

        newPipe.transform.position +=
            target.position - source.position;

        PrefabUtility.RecordPrefabInstancePropertyModifications(
            newPipe.transform
        );

        for (int i = 0; i < connections.Length; i++)
        {
            if (i != connectionIndex)
            {
                targetConnection = connections[i];
                Selection.activeGameObject =
                    connections[i].gameObject;

                break;
            }
        }

        if (connections.Length == 1)
        {
            targetConnection = null;
            Selection.activeGameObject = newPipe;
        }

        SceneView.RepaintAll();
    }
}