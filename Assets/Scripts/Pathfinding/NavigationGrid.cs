using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class NavigationGrid : MonoBehaviour
{
    [Header("Tilemaps")]
    [SerializeField] private Tilemap _groundTilemap;
    [SerializeField] private Tilemap _wallTilemap;

    [Header("Debug")]
    [SerializeField] private bool _showGrid = true;
    [SerializeField] private float _nodeSize = 0.8f;

    private GridNode[,] _grid;

    private BoundsInt _gridBounds;

    public int GridWidth { get; private set; }
    public int GridHeight { get; private set; }

    private void Awake()
    {
        CreateGrid();
    }

    private void CreateGrid()
    {
        if (_groundTilemap == null || _wallTilemap == null)
        {
            Debug.LogError("NavigationGrid is missing a Tilemap reference!");
            return;
        }

        // Use the ground Tilemap to determine the grid dimensions.
        _gridBounds = _groundTilemap.cellBounds;

        GridWidth = _gridBounds.size.x;
        GridHeight = _gridBounds.size.y;

        _grid = new GridNode[GridWidth, GridHeight];

        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                Vector3Int cellPosition = new Vector3Int(
                    _gridBounds.xMin + x,
                    _gridBounds.yMin + y,
                    0
                );

                // Get the center of this tile in world space.
                Vector3 worldPosition =
                    _groundTilemap.GetCellCenterWorld(cellPosition);

                bool hasGround = _groundTilemap.HasTile(cellPosition);
                bool hasWall = _wallTilemap.HasTile(cellPosition);

                bool isWalkable = hasGround && !hasWall;

                _grid[x, y] = new GridNode(
                    x,
                    y,
                    worldPosition,
                    isWalkable
                );
            }
        }

        Debug.Log($"Navigation grid created: {GridWidth} x {GridHeight}");
    }

    public GridNode GetNode(int x, int y)
    {
        if (x < 0 || x >= GridWidth || y < 0 || y >= GridHeight)
            return null;

        return _grid[x, y];
    }

    public GridNode GetNodeFromWorldPosition(Vector3 worldPosition)
    {
        Vector3Int cellPosition =
            _groundTilemap.WorldToCell(worldPosition);

        int x = cellPosition.x - _gridBounds.xMin;
        int y = cellPosition.y - _gridBounds.yMin;

        return GetNode(x, y);
    }

    // Returns the four cardinal neighbours of a node.
    public List<GridNode> GetNeighbours(GridNode node)
    {
        List<GridNode> neighbours = new List<GridNode>();

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (Vector2Int direction in directions)
        {
            int checkX = node.GridX + direction.x;
            int checkY = node.GridY + direction.y;

            GridNode neighbour = GetNode(checkX, checkY);

            if (neighbour != null && neighbour.IsWalkable)
            {
                neighbours.Add(neighbour);
            }
        }

        return neighbours;
    }

    private void OnDrawGizmos()
    {
        if (!_showGrid || _grid == null)
            return;

        for (int x = 0; x < GridWidth; x++)
        {
            for (int y = 0; y < GridHeight; y++)
            {
                GridNode node = _grid[x, y];

                if (node == null)
                    continue;

                Gizmos.color = node.IsWalkable
                    ? new Color(0f, 1f, 0f, 0.25f)
                    : new Color(1f, 0f, 0f, 0.5f);

                Gizmos.DrawCube(
                    node.WorldPosition,
                    Vector3.one * _nodeSize
                );
            }
        }
    }
}
