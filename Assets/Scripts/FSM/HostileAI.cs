using UnityEngine;

public class HostileAI : MonoBehaviour
{
    public enum HostileState
    {
        Patrol,
        Chase,
        Investigate,
        Search
    }
    public enum HostileRole
    {
        Guard,
        Hunter
    }

    [Header("Role")]
    [SerializeField] private HostileRole _role;

    [Header("References")]
    [SerializeField] private AIPathFollower _pathFollower;
    [SerializeField] private Transform _player;
    [SerializeField] private NavigationGrid _navigationGrid;

    [Header("Vision")]
    [SerializeField] private float _detectionRange = 7f;
    [SerializeField] private LayerMask _obstacleMask;

    [Header("Patrol")]
    [SerializeField] private Transform[] _patrolWaypoints;

    [Header("Search")]
    [SerializeField] private float _searchDuration = 3f;

    private HostileState _currentState;

    private int _currentWaypointIndex;
    private float _searchTimer;

    private Vector3 _lastKnownPlayerPosition;
    private bool _hasLastKnownPosition;

    private Vector2Int _lastRequestedTargetCell;
    private bool _hasRequestedTarget;

    private bool _hasInitializedState;

    public HostileState CurrentState => _currentState;

    private void Start()
    {
        ChangeState(HostileState.Patrol);
    }

    private void Update()
    {
        // Check whether the player can currently be seen.
        bool canSeePlayer = CanSeePlayer();

        // State transitions.
        switch (_currentState)
        {
            case HostileState.Patrol:
                if (canSeePlayer)
                {
                    _lastKnownPlayerPosition = _player.position;
                    _hasLastKnownPosition = true;

                    ChangeState(HostileState.Chase);
                }
                break;

            case HostileState.Chase:
                if (canSeePlayer)
                {
                    _lastKnownPlayerPosition = _player.position;
                    _hasLastKnownPosition = true;

                    UpdateDestination(_player.position);
                }
                else
                {
                    ChangeState(HostileState.Investigate);
                }
                break;

            case HostileState.Investigate:
                if (canSeePlayer)
                {
                    _lastKnownPlayerPosition = _player.position;
                    ChangeState(HostileState.Chase);
                }
                else if (_pathFollower.HasReachedDestination)
                {
                    ChangeState(HostileState.Search);
                }
                break;

            case HostileState.Search:
                _searchTimer -= Time.deltaTime;

                if (canSeePlayer)
                {
                    _lastKnownPlayerPosition = _player.position;
                    ChangeState(HostileState.Chase);
                }
                else if (_searchTimer <= 0f)
                {
                    ChangeState(HostileState.Patrol);
                }
                break;
        }
    }

    private void ChangeState(HostileState newState)
    {
        if (_hasInitializedState && _currentState == newState)
            return;

        _hasInitializedState = true;
        _currentState = newState;

        // Clear the old destination when changing states.
        _pathFollower.StopMoving();
        _hasRequestedTarget = false;

        switch (_currentState)
        {
            case HostileState.Patrol:
                BeginPatrol();
                break;

            case HostileState.Chase:
                UpdateDestination(_player.position);
                break;

            case HostileState.Investigate:
                if (_hasLastKnownPosition)
                {
                    UpdateDestination(_lastKnownPlayerPosition);
                }
                else
                {
                    ChangeState(HostileState.Patrol);
                }
                break;

            case HostileState.Search:
                _searchTimer = _searchDuration;
                break;
        }

        Debug.Log($"{name} changed state to {_currentState}");
    }

    private void BeginPatrol()
    {
        if (_patrolWaypoints == null ||
            _patrolWaypoints.Length == 0)
        {
            return;
        }

        UpdateDestination(
            _patrolWaypoints[_currentWaypointIndex].position
        );
    }

    private void UpdatePatrol()
    {
        if (_patrolWaypoints == null ||
            _patrolWaypoints.Length == 0)
        {
            return;
        }

        if (_pathFollower.HasReachedDestination)
        {
            _currentWaypointIndex =
                (_currentWaypointIndex + 1) % _patrolWaypoints.Length;

            UpdateDestination(
                _patrolWaypoints[_currentWaypointIndex].position
            );
        }
    }

    private void UpdateDestination(Vector3 destination)
    {
        if (_navigationGrid == null)
            return;

        GridNode targetNode =
            _navigationGrid.GetNodeFromWorldPosition(destination);

        if (targetNode == null)
            return;

        Vector2Int targetCell =
            new Vector2Int(targetNode.GridX, targetNode.GridY);

        // Don't recalculate if the target is still in the same tile.
        if (_hasRequestedTarget &&
            targetCell == _lastRequestedTargetCell)
        {
            return;
        }

        _lastRequestedTargetCell = targetCell;
        _hasRequestedTarget = true;

        _pathFollower.SetDestination(destination);
    }

    private bool CanSeePlayer()
    {
        if (_player == null)
            return false;

        Vector2 direction =
            (Vector2)(_player.position - transform.position);

        float distance = direction.magnitude;

        if (distance > _detectionRange)
            return false;

        // Check whether a wall blocks the line of sight.
        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            direction.normalized,
            distance,
            _obstacleMask
        );

        return hit.collider == null;
    }

    private void FixedUpdate()
    {
        // Patrol movement is handled separately from state transitions.
        if (_currentState == HostileState.Patrol)
        {
            UpdatePatrol();
        }
    }
}
