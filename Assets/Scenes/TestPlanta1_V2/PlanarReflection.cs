
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PlanarReflection : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public LayerMask reflectionLayers = -1;

    [Header("Settings")]
    [Range(0.1f, 1f)]
    public float resolutionScale = 0.5f;

    public float clipPlaneOffset = 0.02f;

    private Camera reflectionCamera;
    private RenderTexture reflectionTexture;

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += RenderReflection;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= RenderReflection;

        if (reflectionCamera != null)
            Destroy(reflectionCamera.gameObject);

        if (reflectionTexture != null)
        {
            reflectionTexture.Release();
            Destroy(reflectionTexture);
        }
    }

    private void RenderReflection(
        ScriptableRenderContext context, Camera cam)
    {
        if (playerCamera == null || cam != playerCamera)
            return;

        if (reflectionCamera == null)
        {
            GameObject go = new GameObject("ReflectionCamera");
            reflectionCamera = go.AddComponent<Camera>();
            reflectionCamera.enabled = false;

            var data = reflectionCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
        }

        int width = Mathf.Max(1,
            Mathf.RoundToInt(cam.pixelWidth * resolutionScale));

        int height = Mathf.Max(1,
            Mathf.RoundToInt(cam.pixelHeight * resolutionScale));

        if (reflectionTexture == null ||
            reflectionTexture.width != width ||
            reflectionTexture.height != height)
        {
            if (reflectionTexture != null)
            {
                reflectionTexture.Release();
                Destroy(reflectionTexture);
            }

            reflectionTexture = new RenderTexture(
                width, height, 24, RenderTextureFormat.DefaultHDR);

            reflectionTexture.name = "PlanarReflectionRT";
            reflectionTexture.Create();
        }

        reflectionCamera.CopyFrom(cam);
        reflectionCamera.enabled = false;
        reflectionCamera.targetTexture = reflectionTexture;
        reflectionCamera.cullingMask = reflectionLayers;
        reflectionCamera.useOcclusionCulling = false;
        reflectionCamera.backgroundColor = Color.black;

        float planeY = transform.position.y;

        Matrix4x4 reflection = Matrix4x4.identity;
        reflection.m11 = -1f;
        reflection.m13 = 2f * planeY;

        Vector3 reflectedPosition =
            reflection.MultiplyPoint(cam.transform.position);

        reflectionCamera.transform.position = reflectedPosition;

        Vector3 forward =
            reflection.MultiplyVector(cam.transform.forward);

        Vector3 up =
            reflection.MultiplyVector(cam.transform.up);

        reflectionCamera.transform.rotation =
            Quaternion.LookRotation(forward, up);

        reflectionCamera.worldToCameraMatrix =
            cam.worldToCameraMatrix * reflection;

        Vector3 clipPosition =
            transform.position + Vector3.up * clipPlaneOffset;

        Matrix4x4 view = reflectionCamera.worldToCameraMatrix;

        Vector3 cameraSpacePosition =
            view.MultiplyPoint(clipPosition);

        Vector3 cameraSpaceNormal =
            view.MultiplyVector(Vector3.up).normalized;

        Vector4 clipPlane = new Vector4(
            cameraSpaceNormal.x,
            cameraSpaceNormal.y,
            cameraSpaceNormal.z,
            -Vector3.Dot(cameraSpacePosition, cameraSpaceNormal));

        reflectionCamera.projectionMatrix =
            reflectionCamera.CalculateObliqueMatrix(clipPlane);

        bool previousCulling = GL.invertCulling;

        try
        {
            GL.invertCulling = !previousCulling;

            UniversalRenderPipeline.RenderSingleCamera(
                context, reflectionCamera);
        }
        finally
        {
            GL.invertCulling = previousCulling;
        }

        Shader.SetGlobalTexture(
            "_PlanarReflectionTexture", reflectionTexture);
    }
}
