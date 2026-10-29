using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Minimal local movement controller for the gameplay test scene.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class LocalPlayerMovement : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private Camera movementCamera;
    [SerializeField] private float moveSpeed = 4f;

    private Rigidbody _body;
    private InputAction _moveAction;
    private Vector2 _moveInput;

    public float SpeedMultiplier { get; set; } = 1f;
    public float PostureSpeedMultiplier { get; set; } = 1f;
    public bool MovementLocked { get; set; }

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _moveAction = inputActions.FindActionMap("Player", true).FindAction("Move", true);
    }

    private void OnEnable()
    {
        if (_moveAction != null)
        {
            _moveAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (_moveAction != null)
        {
            _moveAction.Disable();
        }
    }

    private void Update()
    {
        _moveInput = _moveAction.ReadValue<Vector2>();
    }

    private void FixedUpdate()
    {
        Vector3 forward = movementCamera.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = movementCamera.transform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 movement = right * _moveInput.x + forward * _moveInput.y;
        movement = Vector3.ClampMagnitude(movement, 1f);

        Vector3 velocity = _body.linearVelocity;
        float speed = MovementLocked ? 0f : moveSpeed * SpeedMultiplier * PostureSpeedMultiplier;
        velocity.x = movement.x * speed;
        velocity.z = movement.z * speed;
        _body.linearVelocity = velocity;
    }
}
