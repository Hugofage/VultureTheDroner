using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lightweight, cached spatial index of Terrain tree positions (no physics).
/// - Supports multiple Terrains (uses Terrain.activeTerrains).
/// - Converts normalized TreeInstance.position to world-space once,
///   buckets into a coarse grid for fast radius queries.
/// - Auto-rebuilds on scene load; you can also call ForceRebuild().
/// </summary>
public class TerrainTreeIndex : MonoBehaviour
{
    public static TerrainTreeIndex Instance { get; private set; }

    [Header("Indexing")]
    [Tooltip("World units per grid cell. Larger = fewer cells, faster builds; smaller = finer culling.")]
    public float cellSize = 25f;

    [Tooltip("Initial list capacity per cell (for fewer resizes).")]
    public int initialCellCapacity = 16;

    [Header("Debug")]
    public bool logBuild = false;

    // grid -> positions
    private readonly Dictionary<Vector2Int, List<Vector3>> _cells = new Dictionary<Vector2Int, List<Vector3>>(2048);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
        ForceRebuild();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ForceRebuild();
    }

    /// <summary>Rebuild the grid from all active Terrains.</summary>
    public void ForceRebuild()
    {
        _cells.Clear();

        var terrains = Terrain.activeTerrains;
        int total = 0;

        for (int t = 0; t < terrains.Length; t++)
        {
            var ter = terrains[t];
            if (!ter || ter.terrainData == null) continue;

            var data = ter.terrainData;
            var size = data.size;
            var basePos = ter.transform.position;
            var trees = data.treeInstances;
            total += trees.Length;

            for (int i = 0; i < trees.Length; i++)
            {
                var ti = trees[i];
                // Convert normalized pos to world
                var wp = new Vector3(
                    basePos.x + ti.position.x * size.x,
                    basePos.y + ti.position.y * size.y,
                    basePos.z + ti.position.z * size.z
                );
                var key = CellKey(wp);
                if (!_cells.TryGetValue(key, out var list))
                {
                    list = new List<Vector3>(initialCellCapacity);
                    _cells[key] = list;
                }
                list.Add(wp);
            }
        }

        if (logBuild)
        {
            Debug.Log($"[TerrainTreeIndex] Built index: {total} trees across {_cells.Count} grid cells (cellSize={cellSize}).");
        }
    }

    /// <summary>
    /// Query tree positions within a planar radius around center.
    /// Results are appended to 'results' (which is cleared first).
    /// Returns number of positions written.
    /// </summary>
    public int Query(Vector3 center, float radius, List<Vector3> results)
    {
        if (results == null) return 0;
        results.Clear();

        if (_cells.Count == 0 || radius <= 0.01f) return 0;

        int minX = Mathf.FloorToInt((center.x - radius) / cellSize);
        int maxX = Mathf.FloorToInt((center.x + radius) / cellSize);
        int minZ = Mathf.FloorToInt((center.z - radius) / cellSize);
        int maxZ = Mathf.FloorToInt((center.z + radius) / cellSize);

        float r2 = radius * radius;

        for (int cx = minX; cx <= maxX; cx++)
        {
            for (int cz = minZ; cz <= maxZ; cz++)
            {
                var key = new Vector2Int(cx, cz);
                if (!_cells.TryGetValue(key, out var list)) continue;

                for (int i = 0; i < list.Count; i++)
                {
                    var p = list[i];
                    float dx = p.x - center.x;
                    float dz = p.z - center.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 <= r2) results.Add(p);
                }
            }
        }

        return results.Count;
    }

    private Vector2Int CellKey(Vector3 worldPos)
    {
        int x = Mathf.FloorToInt(worldPos.x / cellSize);
        int z = Mathf.FloorToInt(worldPos.z / cellSize);
        return new Vector2Int(x, z);
    }
}
