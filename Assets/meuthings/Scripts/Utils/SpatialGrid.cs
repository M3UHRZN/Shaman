using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// A spatial partition grid to optimize proximity queries for high enemy counts (1000+).
/// Replaces expensive Physics.OverlapSphere calls.
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer sistemlerden önce başlat
public class SpatialGrid : MonoBehaviour
{
    public static SpatialGrid Instance { get; private set; }

    [Header("Settings")]
    public int cellSize = 10; // 10x10 meters per cell

    // The grid: Maps a cell coordinate (x,y) to a list of enemies in that cell.
    private Dictionary<Vector2Int, List<Enemy>> _rows = new Dictionary<Vector2Int, List<Enemy>>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Register an enemy to the grid.
    /// </summary>
    public void Register(Enemy enemy)
    {
        Vector2Int cell = GetCellPos(enemy.transform.position);
        AddToBucket(cell, enemy);
    }

    /// <summary>
    /// Unregister an enemy from the grid (when dead/destroyed).
    /// </summary>
    public void Remove(Enemy enemy)
    {
        Vector2Int cell = GetCellPos(enemy.transform.position);

        if (_rows.TryGetValue(cell, out var list))
        {
            list.Remove(enemy);

            // Boş listeyi dictionary'den kaldır (memory leak önleme)
            if (list.Count == 0)
            {
                _rows.Remove(cell);
            }
            return;
        }

        // Fallback: Tüm bucket'larda ara (nadiren olmalı)
        Vector2Int? cellToRemove = null;
        foreach (var kvp in _rows)
        {
            if (kvp.Value.Remove(enemy))
            {
                if (kvp.Value.Count == 0)
                {
                    cellToRemove = kvp.Key;
                }
                break;
            }
        }

        // Dictionary modifikasyonu foreach dışında
        if (cellToRemove.HasValue)
        {
            _rows.Remove(cellToRemove.Value);
            return; // Bulundu ve silindi
        }

        // Bu noktaya geldiyse enemy grid'de hiç yoktu
        // Not: Bu normal olabilir (prefab instance OnDisable'da Initialize() önce gelebilir)
        #if UNITY_EDITOR
        // Sadece debug build'de log, production'da sessiz
        if (Application.isPlaying && enemy != null && enemy.gameObject.activeInHierarchy)
        {
            Debug.LogWarning($"[SpatialGrid] Enemy '{enemy.name}' grid'de bulunamadı! (Muhtemelen Initialize() çağrılmadı)");
        }
        #endif
    }

    /// <summary>
    /// Call this when an enemy moves significantly.
    /// Returns the new cell coordinate.
    /// </summary>
    public void Move(Enemy enemy, Vector3 oldPos)
    {
        Vector2Int oldCell = GetCellPos(oldPos);
        Vector2Int newCell = GetCellPos(enemy.transform.position);

        if (oldCell != newCell)
        {
            // Remove from old
            if (_rows.TryGetValue(oldCell, out var oldList))
            {
                oldList.Remove(enemy);

                // Boş listeyi temizle
                if (oldList.Count == 0)
                {
                    _rows.Remove(oldCell);
                }
            }

            // Add to new
            AddToBucket(newCell, enemy);
        }
    }

    private void AddToBucket(Vector2Int cell, Enemy enemy)
    {
        if (!_rows.TryGetValue(cell, out var list))
        {
            list = new List<Enemy>(64); // Pre-allocate capacity
            _rows[cell] = list;
        }
        list.Add(enemy);
    }

    private Vector2Int GetCellPos(Vector3 pos)
    {
        return new Vector2Int(
            Mathf.FloorToInt(pos.x / cellSize),
            Mathf.FloorToInt(pos.z / cellSize)
        );
    }

    /// <summary>
    /// Finds the nearest enemy within range.
    /// Efficiently checks only relevant grid cells.
    /// </summary>
    public Enemy GetNearestEnemy(Vector3 center, float range, int layerMask = -1, bool validateTag = false, string tag = "")
    {
        // Determine grid cells to check
        int minX = Mathf.FloorToInt((center.x - range) / cellSize);
        int maxX = Mathf.FloorToInt((center.x + range) / cellSize);
        int minY = Mathf.FloorToInt((center.z - range) / cellSize);
        int maxY = Mathf.FloorToInt((center.z + range) / cellSize);

        Enemy nearest = null;
        float minDistSqr = range * range; // Limit search to range

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (_rows.TryGetValue(new Vector2Int(x, y), out var bucket))
                {
                    // Check items in this bucket
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        Enemy e = bucket[i];
                        if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

                        // Layer check replacement (simple layer compare)
                        if (layerMask != -1)
                        {
                            // Shift check: (1 << layer) & mask
                            if (((1 << e.gameObject.layer) & layerMask) == 0) continue;
                        }

                        // Tag check
                        if (validateTag)
                        {
                            if (!e.CompareTag(tag)) continue;
                        }

                        float distSqr = (e.transform.position - center).sqrMagnitude;
                        if (distSqr < minDistSqr)
                        {
                            minDistSqr = distSqr;
                            nearest = e;
                        }
                    }
                }
            }
        }

        return nearest;
    }

    /// <summary>
    /// Returns a list of enemies within the given range.
    /// Used for separation logic (boids) and tower targeting.
    /// </summary>
    /// <param name="maxCount">Optional limit. Use -1 for no limit (tower targeting), 10 for separation.</param>
    public int GetNeighbors(Vector3 center, float range, List<Enemy> results, int maxCount = -1)
    {
        results.Clear();
        int count = 0;
        float rangeSqr = range * range;

        int minX = Mathf.FloorToInt((center.x - range) / cellSize);
        int maxX = Mathf.FloorToInt((center.x + range) / cellSize);
        int minY = Mathf.FloorToInt((center.z - range) / cellSize);
        int maxY = Mathf.FloorToInt((center.z + range) / cellSize);

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (_rows.TryGetValue(new Vector2Int(x, y), out var bucket))
                {
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        Enemy e = bucket[i];
                        if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

                        if ((e.transform.position - center).sqrMagnitude <= rangeSqr)
                        {
                            results.Add(e);
                            count++;
                            
                            // Limit varsa ve aşıldıysa çık
                            if (maxCount > 0 && count >= maxCount) return count;
                        }
                    }
                }
            }
        }
        return count;
    }

    /// <summary>
    /// ULTRA-OPTIMIZED: Radius içindeki tüm düşmanları döndür (Area Denial için).
    /// GC-friendly: Cached static list kullanır.
    /// </summary>
    private static List<Enemy> _cachedEnemyList = new List<Enemy>(64);

    public List<Enemy> GetEnemiesInRadius(Vector3 center, float radius)
    {
        _cachedEnemyList.Clear();
        float radiusSqr = radius * radius;

        int minX = Mathf.FloorToInt((center.x - radius) / cellSize);
        int maxX = Mathf.FloorToInt((center.x + radius) / cellSize);
        int minY = Mathf.FloorToInt((center.z - radius) / cellSize);
        int maxY = Mathf.FloorToInt((center.z + radius) / cellSize);

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (_rows.TryGetValue(new Vector2Int(x, y), out var bucket))
                {
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        Enemy e = bucket[i];
                        if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;

                        float distSqr = (e.transform.position - center).sqrMagnitude;
                        if (distSqr <= radiusSqr)
                        {
                            _cachedEnemyList.Add(e);
                        }
                    }
                }
            }
        }

        return _cachedEnemyList;
    }

    // The grid for Towers
    private Dictionary<Vector2Int, List<Tower>> _towerRows = new Dictionary<Vector2Int, List<Tower>>();

    /// <summary>
    /// Register a tower to the grid.
    /// </summary>
    public void RegisterTower(Tower tower)
    {
        Vector2Int cell = GetCellPos(tower.transform.position);
        if (!_towerRows.TryGetValue(cell, out var list))
        {
            list = new List<Tower>(16);
            _towerRows[cell] = list;
        }
        list.Add(tower);
    }

    /// <summary>
    /// Unregister a tower from the grid.
    /// </summary>
    public void RemoveTower(Tower tower)
    {
        Vector2Int cell = GetCellPos(tower.transform.position);
        if (_towerRows.TryGetValue(cell, out var list))
        {
            list.Remove(tower);

            // Boş listeyi temizle
            if (list.Count == 0)
            {
                _towerRows.Remove(cell);
            }
        }
    }

    /// <summary>
    /// Finds the nearest tower within range.
    /// </summary>
    public Tower GetNearestTower(Vector3 center, float range)
    {
        int minX = Mathf.FloorToInt((center.x - range) / cellSize);
        int maxX = Mathf.FloorToInt((center.x + range) / cellSize);
        int minY = Mathf.FloorToInt((center.z - range) / cellSize);
        int maxY = Mathf.FloorToInt((center.z + range) / cellSize);

        Tower nearest = null;
        float minDistSqr = range * range;

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (_towerRows.TryGetValue(new Vector2Int(x, y), out var bucket))
                {
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        Tower t = bucket[i];
                        if (t == null || t.IsDead || !t.gameObject.activeInHierarchy || t.IsPassive) continue;

                        float distSqr = (t.transform.position - center).sqrMagnitude;
                        if (distSqr < minDistSqr)
                        {
                            minDistSqr = distSqr;
                            nearest = t;
                        }
                    }
                }
            }
        }
        return nearest;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0, 1, 0, 0.3f);
        if (_rows != null)
        {
            foreach (var kvp in _rows)
            {
                Vector3 center = new Vector3(
                    (kvp.Key.x * cellSize) + (cellSize * 0.5f),
                    0,
                    (kvp.Key.y * cellSize) + (cellSize * 0.5f)
                );
                
                // Draw cells that have enemies
                if (kvp.Value.Count > 0)
                {
                    Gizmos.DrawWireCube(center, new Vector3(cellSize, 1, cellSize));
                }
            }
        }
        
        // Towers check logic visualization (Blue)
        Gizmos.color = new Color(0, 0, 1, 0.3f);
        if (_towerRows != null)
        {
            foreach (var kvp in _towerRows)
            {
                if (kvp.Value.Count > 0)
                {
                   // Visualize tower cells if needed
                }
            }
        }
    }
}
