using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TerrainAndObjectsData", menuName = "Scriptable Objects/Terrain And Objects Data")]
public class TerrainAndObjectsData : ScriptableObject
{
    [Header("Terrain")]
    [Tooltip("TerrainData asset that defines heights, textures, trees, and details.")]
    public TerrainData terrainData;

    [Tooltip("World position for the generated terrain GameObject.")]
    public Vector3 terrainPosition = Vector3.zero;

    [Tooltip("Optional material override for the terrain renderer.")]
    public Material terrainMaterial;

    [Header("Scene Objects")]
    [Tooltip("List of objects that should appear in the scene.")]
    public List<SceneObjectInstance> objects = new();
}

[Serializable]
public class SceneObjectInstance
{
    [Tooltip("Prefab to instantiate in the scene.")]
    public GameObject prefab;

    [Tooltip("World position where the prefab will be placed.")]
    public Vector3 position;

    [Tooltip("World rotation (Euler) for the prefab.")]
    public Vector3 rotationEuler;

    [Tooltip("World scale for the instantiated prefab.")]
    public Vector3 scale = Vector3.one;
}
