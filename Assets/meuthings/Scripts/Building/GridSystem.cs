using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Grid sistemi - kule yerleştirme için.
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer sistemlerden önce başlat
public class GridSystem : MonoBehaviour
{
    public static GridSystem Instance { get; private set; }
    
    [Header("Grid Ayarları")]
    [SerializeField] private Vector2Int gridSize = new Vector2Int(10, 10);
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private Vector3 gridOrigin = Vector3.zero;
    
    [Header("Görsel")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private Color emptyColor = new Color(0f, 1f, 0f, 0.3f);
    [SerializeField] private Color occupiedColor = new Color(1f, 0f, 0f, 0.3f);
    
    private GridCell[,] _cells;
    
    public Vector2Int GridSize => gridSize;
    public float CellSize => cellSize;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        
        InitializeGrid();
    }
    
    /// <summary>
    /// Grid'i başlat.
    /// </summary>
    private void InitializeGrid()
    {
        _cells = new GridCell[gridSize.x, gridSize.y];
        
        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                Vector2Int gridPos = new Vector2Int(x, y);
                Vector3 worldPos = GridToWorld(gridPos);
                _cells[x, y] = new GridCell(gridPos, worldPos);
            }
        }
    }
    
    /// <summary>
    /// Grid koordinatını dünya koordinatına çevir.
    /// </summary>
    public Vector3 GridToWorld(Vector2Int gridPos)
    {
        return gridOrigin + new Vector3(
            gridPos.x * cellSize + cellSize / 2f,
            0f,
            gridPos.y * cellSize + cellSize / 2f
        );
    }
    
    /// <summary>
    /// Dünya koordinatını grid koordinatına çevir.
    /// </summary>
    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        Vector3 relative = worldPos - gridOrigin;
        int x = Mathf.FloorToInt(relative.x / cellSize);
        int y = Mathf.FloorToInt(relative.z / cellSize);
        return new Vector2Int(x, y);
    }
    
    /// <summary>
    /// Grid pozisyonu geçerli mi?
    /// </summary>
    public bool IsValidPosition(Vector2Int gridPos)
    {
        return gridPos.x >= 0 && gridPos.x < gridSize.x &&
               gridPos.y >= 0 && gridPos.y < gridSize.y;
    }
    
    /// <summary>
    /// Hücre boş mu?
    /// </summary>
    public bool IsCellEmpty(Vector2Int gridPos)
    {
        if (!IsValidPosition(gridPos)) return false;
        return !_cells[gridPos.x, gridPos.y].IsOccupied;
    }
    
    /// <summary>
    /// Hücredeki kuleyi al.
    /// </summary>
    public Tower GetTower(Vector2Int gridPos)
    {
        if (!IsValidPosition(gridPos)) return null;
        return _cells[gridPos.x, gridPos.y].tower;
    }
    
    /// <summary>
    /// Hücreye kule yerleştir.
    /// </summary>
    public void PlaceTower(Vector2Int gridPos, Tower tower)
    {
        if (!IsValidPosition(gridPos)) return;
        _cells[gridPos.x, gridPos.y].tower = tower;
    }

    /// <summary>
    /// Hücreden kule kaldır.
    /// </summary>
    public void RemoveTower(Vector2Int gridPos)
    {
        if (!IsValidPosition(gridPos)) return;
        _cells[gridPos.x, gridPos.y].tower = null;
    }

    /// <summary>
    /// Hücredeki kule beklenen kuleyse kaldır.
    /// Başka bir kule varsa dokunma (fusion sonrası eski kulenin OnDestroy temizlemesini engeller).
    /// </summary>
    public void RemoveTowerIfMatches(Vector2Int gridPos, Tower expectedTower)
    {
        if (!IsValidPosition(gridPos)) return;
        if (_cells[gridPos.x, gridPos.y].tower != expectedTower) return;

        _cells[gridPos.x, gridPos.y].tower = null;
    }

    /// <summary>
    /// Atomik yerleştirme: Hücre boşsa kuleyi yerleştir ve true döndür.
    /// Hücre doluysa hiçbir şey yapma ve false döndür.
    /// Bu metod kontrol ve yerleştirmeyi tek adımda yapar, race condition'ı önler.
    /// </summary>
    public bool TryPlaceTower(Vector2Int gridPos, Tower tower)
    {
        if (!IsValidPosition(gridPos)) return false;
        if (_cells[gridPos.x, gridPos.y].IsOccupied) return false;

        _cells[gridPos.x, gridPos.y].tower = tower;
        return true;
    }

    /// <summary>
    /// Atomik fusion: Hücrede beklenen tower varsa onu kaldır ve yeni tower'ı yerleştir.
    /// Beklenen tower değilse (başka biri araya girmişse) false döndür.
    /// </summary>
    public bool TrySwapTower(Vector2Int gridPos, Tower expectedOldTower, Tower newTower)
    {
        if (!IsValidPosition(gridPos)) return false;

        Tower current = _cells[gridPos.x, gridPos.y].tower;
        if (current != expectedOldTower) return false;

        _cells[gridPos.x, gridPos.y].tower = newTower;
        return true;
    }
    
    /// <summary>
    /// Hücreyi al.
    /// </summary>
    public GridCell GetCell(Vector2Int gridPos)
    {
        if (!IsValidPosition(gridPos)) return null;
        return _cells[gridPos.x, gridPos.y];
    }
    
    /// <summary>
    /// Tüm kuleleri döndür.
    /// </summary>
    public List<Tower> GetAllTowers()
    {
        List<Tower> towers = new List<Tower>();
        
        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                if (_cells[x, y].tower != null)
                {
                    towers.Add(_cells[x, y].tower);
                }
            }
        }
        
        return towers;
    }
    
    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        
        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                Vector3 center = gridOrigin + new Vector3(
                    x * cellSize + cellSize / 2f,
                    0.01f,
                    y * cellSize + cellSize / 2f
                );
                
                bool occupied = _cells != null && _cells[x, y] != null && _cells[x, y].IsOccupied;
                Gizmos.color = occupied ? occupiedColor : emptyColor;
                Gizmos.DrawCube(center, new Vector3(cellSize * 0.95f, 0.02f, cellSize * 0.95f));
            }
        }
    }
}
