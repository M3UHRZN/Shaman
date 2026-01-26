using UnityEngine;

/// <summary>
/// Grid hücresi verisi.
/// </summary>
[System.Serializable]
public class GridCell
{
    public Vector2Int position;
    public Vector3 worldPosition;
    public Tower tower;
    
    public bool IsOccupied => tower != null;
    
    public GridCell(Vector2Int pos, Vector3 worldPos)
    {
        position = pos;
        worldPosition = worldPos;
        tower = null;
    }
}
