using UnityEngine;

public class GridNode
{
    public int GridX { get; private set; }
    public int GridY { get; private set; }

    public Vector3 WorldPosition { get; private set; }
    public bool IsWalkable { get; private set; }

    // A* pathfinding costs.
    public int GCost;
    public int HCost;

    public int FCost => GCost + HCost;

    // Used to reconstruct the final path.
    public GridNode Parent;

    public GridNode(int gridX, int gridY, Vector3 worldPosition, bool isWalkable)
    {
        GridX = gridX;
        GridY = gridY;
        WorldPosition = worldPosition;
        IsWalkable = isWalkable;
    }

    public void ResetPathData()
    {
        GCost = 0;
        HCost = 0;
        Parent = null;
    }
}
