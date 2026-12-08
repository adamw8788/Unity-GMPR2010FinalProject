using System.Collections.Generic;
using UnityEngine;

public class AStarPathfinder : MonoBehaviour
{
    [SerializeField] private NavigationGrid _navigationGrid;

    private const int MoveCost = 10;

    public List<GridNode> FindPath(Vector3 startPosition, Vector3 targetPosition)
    {
        GridNode startNode =
            _navigationGrid.GetNodeFromWorldPosition(startPosition);

        GridNode targetNode =
            _navigationGrid.GetNodeFromWorldPosition(targetPosition);

        // Validate the start and destination.
        if (startNode == null || targetNode == null)
            return null;

        if (!startNode.IsWalkable || !targetNode.IsWalkable)
            return null;

        // Reset costs and parent references from previous searches.
        for (int x = 0; x < _navigationGrid.GridWidth; x++)
        {
            for (int y = 0; y < _navigationGrid.GridHeight; y++)
            {
                _navigationGrid.GetNode(x, y).ResetPathData();
            }
        }

        List<GridNode> openList = new List<GridNode>();
        HashSet<GridNode> closedList = new HashSet<GridNode>();

        startNode.GCost = 0;
        startNode.HCost = GetDistance(startNode, targetNode);

        openList.Add(startNode);

        while (openList.Count > 0)
        {
            GridNode currentNode = GetLowestFCostNode(openList);

            openList.Remove(currentNode);
            closedList.Add(currentNode);

            // We reached the destination.
            if (currentNode == targetNode)
            {
                return RetracePath(startNode, targetNode);
            }

            foreach (GridNode neighbour in
                     _navigationGrid.GetNeighbours(currentNode))
            {
                if (closedList.Contains(neighbour))
                    continue;

                int tentativeGCost =
                    currentNode.GCost + MoveCost;

                if (tentativeGCost < neighbour.GCost ||
                    !openList.Contains(neighbour))
                {
                    neighbour.GCost = tentativeGCost;
                    neighbour.HCost = GetDistance(neighbour, targetNode);
                    neighbour.Parent = currentNode;

                    if (!openList.Contains(neighbour))
                    {
                        openList.Add(neighbour);
                    }
                }
            }
        }

        // No valid path could be found.
        return null;
    }

    private GridNode GetLowestFCostNode(List<GridNode> nodes)
    {
        GridNode lowestNode = nodes[0];

        foreach (GridNode node in nodes)
        {
            if (node.FCost < lowestNode.FCost ||
                (node.FCost == lowestNode.FCost &&
                 node.HCost < lowestNode.HCost))
            {
                lowestNode = node;
            }
        }

        return lowestNode;
    }

    private int GetDistance(GridNode a, GridNode b)
    {
        int distanceX = Mathf.Abs(a.GridX - b.GridX);
        int distanceY = Mathf.Abs(a.GridY - b.GridY);

        return (distanceX + distanceY) * MoveCost;
    }

    private List<GridNode> RetracePath(
        GridNode startNode,
        GridNode targetNode)
    {
        List<GridNode> path = new List<GridNode>();

        GridNode currentNode = targetNode;

        while (currentNode != startNode)
        {
            path.Add(currentNode);
            currentNode = currentNode.Parent;

            if (currentNode == null)
                return null;
        }

        path.Reverse();

        return path;
    }
}
