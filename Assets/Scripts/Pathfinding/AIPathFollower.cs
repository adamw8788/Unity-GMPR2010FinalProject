using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class AIPathFollower : MonoBehaviour
{
    [Header("Pathfinding")]
    [SerializeField] private AStarPathfinder _pathfinder;
    [SerializeField] private float _moveSpeed = 3f;
    [SerializeField] private float _arrivalDistance = 0.05f;

    private Rigidbody2D _rb;

    private List<GridNode> _path;
    private int _currentPathIndex;

    public bool HasPath => _path != null &&
                           _currentPathIndex < _path.Count;

    public bool HasReachedDestination => !HasPath;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    public void SetDestination(Vector3 destination)
    {
        _path = _pathfinder.FindPath(
            transform.position,
            destination
        );

        _currentPathIndex = 0;

        if (_path == null)
        {
            Debug.LogWarning(
                $"{name} could not find a path to {destination}"
            );
        }
    }

    public void StopMoving()
    {
        _path = null;
        _currentPathIndex = 0;
    }

    private void FixedUpdate()
    {
        FollowPath();
    }

    private void FollowPath()
    {
        if (!HasPath)
            return;

        Vector2 targetPosition =
            _path[_currentPathIndex].WorldPosition;

        Vector2 newPosition = Vector2.MoveTowards(
            _rb.position,
            targetPosition,
            _moveSpeed * Time.fixedDeltaTime
        );

        _rb.MovePosition(newPosition);

        if (Vector2.Distance(newPosition, targetPosition)
            <= _arrivalDistance)
        {
            _rb.position = targetPosition;
            _currentPathIndex++;
        }
    }
}

