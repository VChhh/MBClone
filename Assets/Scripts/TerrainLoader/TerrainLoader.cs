using UnityEngine;

/// <summary>
/// Instantiates a terrain and its related scene objects from a TerrainAndObjectsData asset.
/// Attach this to an empty GameObject in the scene and assign the data asset.
/// </summary>
public class TerrainLoader : MonoBehaviour
{
    [SerializeField] private TerrainAndObjectsData terrainAndObjects;
    [SerializeField] private Transform terrainParent;
    [SerializeField] private Transform objectsParent;

    private void Start()
    {
        if (terrainAndObjects == null)
        {
            Debug.LogWarning("TerrainLoader has no TerrainAndObjectsData assigned.");
            return;
        }

        LoadTerrain();
        LoadObjects();
    }

    private void LoadTerrain()
    {
        if (terrainAndObjects.terrainData == null)
        {
            Debug.LogWarning("TerrainLoader: terrainData is missing on the assigned TerrainAndObjectsData.");
            return;
        }

        var terrainGO = Terrain.CreateTerrainGameObject(terrainAndObjects.terrainData);
        terrainGO.name = "Generated Terrain";

        if (terrainParent != null)
        {
            terrainGO.transform.SetParent(terrainParent, worldPositionStays: true);
        }

        terrainGO.transform.position = terrainAndObjects.terrainPosition;

        var terrain = terrainGO.GetComponent<Terrain>();
        if (terrainAndObjects.terrainMaterial != null)
        {
            terrain.materialTemplate = terrainAndObjects.terrainMaterial;
        }
    }

    private void LoadObjects()
    {
        if (terrainAndObjects.objects == null || terrainAndObjects.objects.Count == 0)
        {
            return;
        }

        foreach (var entry in terrainAndObjects.objects)
        {
            if (entry?.prefab == null)
            {
                Debug.LogWarning("TerrainLoader: Skipping object entry with no prefab.");
                continue;
            }

            var rotation = Quaternion.Euler(entry.rotationEuler);
            var instance = Instantiate(entry.prefab, entry.position, rotation, objectsParent);
            instance.transform.localScale = entry.scale;
        }
    }
}
