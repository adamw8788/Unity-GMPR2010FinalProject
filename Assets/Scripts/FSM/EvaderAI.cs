using UnityEngine;

public class EvaderAI : MonoBehaviour
{
    public enum EvaderState
    {
        Wander,
        Flee,
        Hide,
        Recover
    }

    [Header("References")]
    [SerializeField] private AIPathFollower _pathFollower;
    [SerializeField] private NavigationGrid _navigationGrid;
    [SerializeField] private Transform[] _hostileAgents;
    [SerializeField] private Transform[] _hidingSpots;

    [Header("Threat Detection")]
    [SerializeField] private float _threatRadius = 6f;
    [SerializeField] private float _immediateDangerRadius = 2f;

    [Header("State Timers")]
    [SerializeField] private float _safeDuration = 2f;
    [SerializeField] private float _hideDuration = 3f;
    [SerializeField] private float _recoverDuration = 2f;

    [Header("Wandering")]
    [SerializeField] private int _wanderAttempts = 30;

    private EvaderState _currentState;

    private Transform _nearestHostile;
    private Transform _targetHidingSpot;

    private float _safeTimer;
    private float _hideTimer;
    private float _recoverTimer;

    private bool _hasInitialized;

    public EvaderState CurrentState => _currentState;

    private void Start()
    {
        ChangeState(EvaderState.Wander);
    }

    private void Update()
    {
        FindNearestHostile();

        switch (_currentState)
        {
            case EvaderState.Wander:
                UpdateWander();
                break;

            case EvaderState.Flee:
                UpdateFlee();
                break;

            case EvaderState.Hide:
                UpdateHide();
                break;

            case EvaderState.Recover:
                UpdateRecover();
                break;
        }
    }

    private void ChangeState(EvaderState newState)
    {
        if (_hasInitialized && _currentState == newState)
            return;

        _hasInitialized = true;
        _currentState = newState;

        // Clear the previous movement destination.
        _pathFollower.StopMoving();

        switch (_currentState)
        {
            case EvaderState.Wander:
                _targetHidingSpot = null;
                ChooseWanderDestination();
                break;

            case EvaderState.Flee:
                _safeTimer = 0f;
                _targetHidingSpot = null;
                ChooseFleeDestination();
                break;

            case EvaderState.Hide:
                _hideTimer = _hideDuration;
                _safeTimer = 0f;
                _pathFollower.StopMoving();
                break;

            case EvaderState.Recover:
                _recoverTimer = _recoverDuration;
                _safeTimer = 0f;
                _pathFollower.StopMoving();
                break;
        }

        Debug.Log($"{name} changed state to {_currentState}");
    }

    // -------------------------
    // WANDER
    // -------------------------

    private void UpdateWander()
    {
        if (IsThreatNearby())
        {
            ChangeState(EvaderState.Flee);
            return;
        }

        // Choose another random destination when we arrive.
        if (_pathFollower.HasReachedDestination)
        {
            ChooseWanderDestination();
        }
    }

    private void ChooseWanderDestination()
    {
        for (int i = 0; i < _wanderAttempts; i++)
        {
            int x = Random.Range(0, _navigationGrid.GridWidth);
            int y = Random.Range(0, _navigationGrid.GridHeight);

            GridNode node = _navigationGrid.GetNode(x, y);

            if (node == null || !node.IsWalkable)
                continue;

            if (Vector2.Distance(transform.position,
                node.WorldPosition) < 0.5f)
            {
                continue;
            }

            _pathFollower.SetDestination(node.WorldPosition);

            if (_pathFollower.HasPath)
                return;
        }

        Debug.LogWarning($"{name} could not find a wander destination.");
    }

    // -------------------------
    // FLEE
    // -------------------------

    private void UpdateFlee()
    {
        float threatDistance = GetNearestHostileDistance();

        // Track how long the hostile agents have stayed away.
        if (threatDistance > _threatRadius)
        {
            _safeTimer += Time.deltaTime;
        }
        else
        {
            _safeTimer = 0f;
        }

        // Reached a hiding spot and immediate danger has passed.
        if (_targetHidingSpot != null &&
            _pathFollower.HasReachedDestination &&
            threatDistance > _immediateDangerRadius)
        {
            ChangeState(EvaderState.Hide);
            return;
        }

        // Danger has passed for long enough.
        if (_safeTimer >= _safeDuration)
        {
            ChangeState(EvaderState.Recover);
        }
    }

    private void ChooseFleeDestination()
    {
        Transform bestHidingSpot = null;
        float bestHidingDistance = -1f;

        // Find the hiding spot furthest from the nearest hostile.
        if (_nearestHostile != null && _hidingSpots != null)
        {
            foreach (Transform spot in _hidingSpots)
            {
                if (spot == null)
                    continue;

                float threatDistance =
                    Vector2.Distance(spot.position, _nearestHostile.position);

                if (threatDistance <= _immediateDangerRadius)
                    continue;

                float travelDistance =
                    Vector2.Distance(transform.position, spot.position);

                // Prefer safer spots, with a small preference for closer ones.
                float score = threatDistance - travelDistance * 0.25f;

                if (score > bestHidingDistance)
                {
                    bestHidingDistance = score;
                    bestHidingSpot = spot;
                }
            }
        }

        // Try to find a reachable hiding spot.
        if (bestHidingSpot != null)
        {
            _pathFollower.SetDestination(bestHidingSpot.position);

            if (_pathFollower.HasPath)
            {
                _targetHidingSpot = bestHidingSpot;
                return;
            }
        }

        // If no hiding spot is reachable, choose a safer grid position.
        ChooseSafeGridDestination();
    }

    private void ChooseSafeGridDestination()
    {
        if (_nearestHostile == null)
            return;

        GridNode bestNode = null;
        float bestScore = float.MinValue;

        // Sample random walkable nodes and score their safety.
        for (int i = 0; i < _wanderAttempts; i++)
        {
            int x = Random.Range(0, _navigationGrid.GridWidth);
            int y = Random.Range(0, _navigationGrid.GridHeight);

            GridNode node = _navigationGrid.GetNode(x, y);

            if (node == null || !node.IsWalkable)
                continue;

            if (Vector2.Distance(transform.position,
                node.WorldPosition) < 0.5f)
            {
                continue;
            }

            float threatDistance = Vector2.Distance(
                node.WorldPosition,
                _nearestHostile.position
            );

            float travelDistance = Vector2.Distance(
                transform.position,
                node.WorldPosition
            );

            float score = threatDistance - travelDistance * 0.25f;

            if (score > bestScore)
            {
                bestScore = score;
                bestNode = node;
            }
        }

        if (bestNode != null)
        {
            _pathFollower.SetDestination(bestNode.WorldPosition);
        }
        else
        {
            Debug.LogWarning($"{name} could not find a safe destination.");
        }
    }

    // -------------------------
    // HIDE
    // -------------------------

    private void UpdateHide()
    {
        _hideTimer -= Time.deltaTime;

        float threatDistance = GetNearestHostileDistance();

        // An enemy has approached too closely.
        if (threatDistance <= _immediateDangerRadius)
        {
            ChangeState(EvaderState.Flee);
            return;
        }

        // Track how long the hostile agents have stayed away.
        if (threatDistance > _threatRadius)
        {
            _safeTimer += Time.deltaTime;
        }
        else
        {
            _safeTimer = 0f;
        }

        // Hide timer and safe timer must both finish.
        if (_hideTimer <= 0f && _safeTimer >= _safeDuration)
        {
            ChangeState(EvaderState.Recover);
        }
    }

    // -------------------------
    // RECOVER
    // -------------------------

    private void UpdateRecover()
    {
        if (IsThreatNearby())
        {
            ChangeState(EvaderState.Flee);
            return;
        }

        _recoverTimer -= Time.deltaTime;

        if (_recoverTimer <= 0f)
        {
            ChangeState(EvaderState.Wander);
        }
    }

    // -------------------------
    // THREAT DETECTION
    // -------------------------

    private void FindNearestHostile()
    {
        _nearestHostile = null;

        float closestDistance = float.MaxValue;

        if (_hostileAgents == null)
            return;

        foreach (Transform hostile in _hostileAgents)
        {
            if (hostile == null)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                hostile.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                _nearestHostile = hostile;
            }
        }
    }

    private float GetNearestHostileDistance()
    {
        if (_nearestHostile == null)
            return float.MaxValue;

        return Vector2.Distance(
            transform.position,
            _nearestHostile.position
        );
    }

    private bool IsThreatNearby()
    {
        return GetNearestHostileDistance() <= _threatRadius;
    }
}
