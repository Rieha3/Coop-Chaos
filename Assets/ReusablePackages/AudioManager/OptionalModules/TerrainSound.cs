using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Detects the dominant painted Unity Terrain layer beneath a tracked position.
/// Independent of player controllers and audio playback systems.
/// Add one component per tracked object, or assign a separate target Transform.
/// </summary>
public class TerrainSound : MonoBehaviour
{
    [SerializeField, Tooltip("Optional target. If empty, this object's Transform is used.")]
    private Transform target;

    [SerializeField, Min(0.02f), Tooltip("Seconds between terrain checks (unscaled time).")]
    private float checkInterval = 0.2f;

    [SerializeField, Tooltip("Log only when the detected terrain or layer changes.")]
    private bool debugLogging;

    [Serializable]
    public class TerrainLayerChangedEvent : UnityEvent<TerrainLayer> { }

    [SerializeField, Tooltip("Invoked when the detected terrain or layer changes. Null means no layer.")]
    private TerrainLayerChangedEvent onTerrainLayerChanged = new TerrainLayerChangedEvent();

    // State belongs to this instance, not to all tracked objects globally.
    public Terrain CurrentTerrain { get; private set; }
    public TerrainLayer CurrentLayer { get; private set; }
    public int CurrentLayerIndex { get; private set; } = -1;
    public event Action<Terrain, TerrainLayer, int> TerrainChanged;

    private float nextCheckTime;
    private bool hasSample;

    private void OnEnable()
    {
        hasSample = false;
        nextCheckTime = Time.unscaledTime;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckTime) return;
        RefreshTerrain();
    }

    /// <summary>Samples immediately and notifies listeners if the result changes.</summary>
    public void RefreshTerrain()
    {
        nextCheckTime = Time.unscaledTime + Mathf.Max(0.02f, checkInterval);
        Vector3 position = target != null ? target.position : transform.position;
        TryGetDominantLayer(position, out Terrain terrain, out TerrainLayer layer, out int index);

        if (hasSample && CurrentTerrain == terrain && CurrentLayer == layer && CurrentLayerIndex == index)
            return;

        hasSample = true;
        CurrentTerrain = terrain;
        CurrentLayer = layer;
        CurrentLayerIndex = index;

        if (debugLogging)
            Debug.Log($"TerrainSound: {(layer != null ? layer.name : "No terrain layer")} ({index})", this);

        TerrainChanged?.Invoke(terrain, layer, index);
        onTerrainLayerChanged?.Invoke(layer);
    }

    /// <summary>
    /// Finds the dominant painted layer at any world position without requiring a component.
    /// Uses horizontal terrain bounds, not a physics ground-contact test.
    /// If terrains overlap, chooses the highest sampled surface at or below the position;
    /// if none is below, chooses the nearest surface above it.
    /// </summary>
    public static bool TryGetDominantLayer(Vector3 position, out Terrain terrain,
        out TerrainLayer layer, out int index)
    {
        terrain = null;
        layer = null;
        index = -1;
        float bestDistance = float.PositiveInfinity;
        bool bestBelow = false;

        foreach (Terrain candidate in Terrain.activeTerrains)
        {
            if (candidate == null || candidate.terrainData == null) continue;
            TerrainData data = candidate.terrainData;
            Vector3 local = position - candidate.transform.position;
            if (data.size.x <= 0f || data.size.z <= 0f || local.x < 0f || local.z < 0f ||
                local.x > data.size.x || local.z > data.size.z) continue;

            float u = local.x / data.size.x;
            float v = local.z / data.size.z;
            float surface = candidate.transform.position.y + data.GetInterpolatedHeight(u, v);
            bool below = surface <= position.y;
            float distance = Mathf.Abs(position.y - surface);
            if (terrain == null || (below && !bestBelow) || (below == bestBelow && distance < bestDistance))
            {
                terrain = candidate;
                bestBelow = below;
                bestDistance = distance;
            }
        }

        if (terrain == null) return false;
        TerrainData selected = terrain.terrainData;
        if (selected.alphamapWidth <= 0 || selected.alphamapHeight <= 0 || selected.alphamapLayers <= 0)
            return false;

        Vector3 offset = position - terrain.transform.position;
        // Clamp the far edge to the last valid texel, avoiding out-of-range indices.
        int x = Mathf.Clamp(Mathf.FloorToInt(offset.x / selected.size.x * selected.alphamapWidth), 0, selected.alphamapWidth - 1);
        int z = Mathf.Clamp(Mathf.FloorToInt(offset.z / selected.size.z * selected.alphamapHeight), 0, selected.alphamapHeight - 1);

        // Read only the required texel instead of caching the entire alphamap.
        float[,,] weights = selected.GetAlphamaps(x, z, 1, 1);
        float strongest = 0f;
        for (int i = 0; i < weights.GetLength(2); i++)
        {
            float weight = weights[0, 0, i];
            if (weight > strongest)
            {
                strongest = weight;
                index = i;
            }
        }

        TerrainLayer[] layers = selected.terrainLayers;
        if (index < 0 || index >= layers.Length || layers[index] == null)
        {
            index = -1;
            return false;
        }
        layer = layers[index];
        return true;
    }
}
