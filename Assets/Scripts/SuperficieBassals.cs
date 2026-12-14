using UnityEngine;

public class SuperficieBassals : MonoBehaviour
{
    [Header("Configuració dels bassals")]
    public Texture2D metallicMap;

    [Range(0f, 1f)]
    public float puddleThreshold = 0.7f;

    public bool EsBassal(RaycastHit hit)
    {
        if (metallicMap == null || !metallicMap.isReadable)
            return false;

        if (!(hit.collider is MeshCollider))
            return false;

        Vector2 uv = hit.textureCoord;

        float smoothness = metallicMap.GetPixelBilinear(
            uv.x, uv.y).a;

        return smoothness >= puddleThreshold;
    }
}