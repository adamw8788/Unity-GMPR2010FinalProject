using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 5f;

    [Header("Input")]
    [SerializeField] private InputActionReference _moveAction;

    private Rigidbody2D _rb;
    private Vector2 _moveInput;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        _moveAction.action.Enable();
    }

    private void OnDisable()
    {
        _moveAction.action.Disable();
    }

    private void Update()
    {
        // Read movement input.
        _moveInput = _moveAction.action.ReadValue<Vector2>();

        // Prevent diagonal movement from being faster.
        _moveInput = _moveInput.normalized;
    }

    private void FixedUpdate()
    {
        // Move using Rigidbody2D physics.
        Vector2 movement = _moveInput * _moveSpeed * Time.fixedDeltaTime;

        _rb.MovePosition(_rb.position + movement);
    }
}

