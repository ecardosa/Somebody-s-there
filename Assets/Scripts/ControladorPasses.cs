using UnityEngine;

public class ControladorPasses : MonoBehaviour
{
    [Header("Àudio")]
    public AudioSource audioSource;
    public AudioClip passaCarretera; // PASSA
    public AudioClip passaTerra;     // PASSA TERRA
    public AudioClip passaGespa;     // PASSA GESPA
    public AudioClip passaBassal;    // PASSA AIGUA

    [Header("Volum de cada passa")]
    [Range(0f, 2f)] public float volumCarretera = 2.0f;
    [Range(0f, 2f)] public float volumTerra = 1.0f;
    [Range(0f, 2f)] public float volumGespa = 1.0f;
    [Range(0f, 2f)] public float volumBassal = 1.0f;

    [Header("Variació de Pitch")]
    public float pitchMinCarretera = 0.95f;
    public float pitchMaxCarretera = 1.05f;

    [Space]
    public float pitchMinBassal = 0.9f;
    public float pitchMaxBassal = 1.1f;

    [Space]
    public float pitchMinTerraGespa = 0.9f;
    public float pitchMaxTerraGespa = 1.1f;

    [Header("Configuració del Terrain")]
    [Tooltip("Índex de la capa de terra a les Terrain Layers (comença per 0)")]
    public int indexTexturaTerra = 0;
    [Tooltip("Índex de la capa de gespa a les Terrain Layers")]
    public int indexTexturaGespa = 1;

    [Header("Configuració del Raycast")]
    public float distanciaRaycast = 1.5f;
    public LayerMask capesTerra; // Selecciona les capes que es poden trepitjar

    // Crida aquest mètode cada vegada que el jugador faci una passa
    // (des del teu script de moviment o des d'un Animation Event)
    public void ReproduirPassa()
    {
        RaycastHit hit;

        if (Physics.Raycast(
            transform.position + Vector3.up * 0.5f,
            Vector3.down,
            out hit,
            distanciaRaycast,
            capesTerra))
        {
            AudioClip clipAReproduir = passaGespa;
            float volumAReproduir = volumGespa;
            float pitchMin = pitchMinTerraGespa;
            float pitchMax = pitchMaxTerraGespa;

            SuperficieBassals superficie =
                hit.collider.GetComponent<SuperficieBassals>();

            // 1. Terra interior amb bassals.
            if (superficie != null)
            {
                if (superficie.EsBassal(hit))
                {
                    clipAReproduir = passaBassal;
                    volumAReproduir = volumBassal;
                    pitchMin = pitchMinBassal;
                    pitchMax = pitchMaxBassal;
                }
                else
                {
                    clipAReproduir = passaCarretera;
                    volumAReproduir = volumCarretera;
                    pitchMin = pitchMinCarretera;
                    pitchMax = pitchMaxCarretera;
                }
            }

            // 2. Carretera.
            else if (hit.collider.CompareTag("Carretera"))
            {
                clipAReproduir = passaCarretera;
                volumAReproduir = volumCarretera;
                pitchMin = pitchMinCarretera;
                pitchMax = pitchMaxCarretera;
            }

            // 3. Terrain de Unity.
            else if (hit.collider.GetComponent<Terrain>() != null)
            {
                Terrain terreny =
                    hit.collider.GetComponent<Terrain>();

                int indexTextura =
                    ObtenirTexturaDominant(hit.point, terreny);

                if (indexTextura == indexTexturaTerra)
                {
                    clipAReproduir = passaTerra;
                    volumAReproduir = volumTerra;
                }
                else if (indexTextura == indexTexturaGespa)
                {
                    clipAReproduir = passaGespa;
                    volumAReproduir = volumGespa;
                }
            }

            // Reproducció del so.
            if (clipAReproduir != null && audioSource != null)
            {
                audioSource.pitch = Random.Range(pitchMin, pitchMax);
                audioSource.PlayOneShot(
                    clipAReproduir, volumAReproduir);
            }
        }
    }

    // Llegeix l'Alphamap del Terrain per saber quina textura té més pes en un punt concret
    private int ObtenirTexturaDominant(Vector3 posicioMon, Terrain terreny)
    {
        TerrainData terrainData = terreny.terrainData;
        Vector3 posicioTerreny = terreny.transform.position;

        // Convertim la posició del món a coordenades del mapa de textures (splatmap)
        int mapX = (int)(((posicioMon.x - posicioTerreny.x) / terrainData.size.x) * terrainData.alphamapWidth);
        int mapZ = (int)(((posicioMon.z - posicioTerreny.z) / terrainData.size.z) * terrainData.alphamapHeight);

        // Evitem errors si el jugador és just al límit del terreny
        mapX = Mathf.Clamp(mapX, 0, terrainData.alphamapWidth - 1);
        mapZ = Mathf.Clamp(mapZ, 0, terrainData.alphamapHeight - 1);

        // Obtenim els pesos de totes les textures en aquell píxel concret (1x1)
        float[,,] splatmapData = terrainData.GetAlphamaps(mapX, mapZ, 1, 1);

        int indexDominant = 0;
        float pesMaxim = 0f;

        for (int i = 0; i < splatmapData.GetLength(2); i++)
        {
            if (splatmapData[0, 0, i] > pesMaxim)
            {
                pesMaxim = splatmapData[0, 0, i];
                indexDominant = i;
            }
        }

        return indexDominant;
    }
}