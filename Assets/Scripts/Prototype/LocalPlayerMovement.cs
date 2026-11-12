using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Minimal local movement controller for the gameplay test scene.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SurvivorInput))]
public sealed class LocalPlayerMovement : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private Camera movementCamera;
    [SerializeField] private float moveSpeed = 4f;

    private Rigidbody _body;
    private SurvivorInput _input;
    private SurvivorAbilities _abilities;
    [SerializeField] private float runSpeed = 6f; // Provisional.
    public Vector3 MoveDirection { get; private set; }
    public bool IsRunning { get; private set; }
    private Vector2 _moveInput;

    public float SpeedMultiplier { get; set; } = 1f;
    public float PostureSpeedMultiplier { get; set; } = 1f;
    public bool MovementLocked { get; set; }
    public bool IsRestrained => GetComponent<SurvivorRestraint>() is SurvivorRestraint restraint && restraint.IsTrapped;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        if (movementCamera == null) movementCamera = Camera.main;
        if (movementCamera == null) { Debug.LogError("Survivor motor requires a movement camera.", this); enabled = false; }
        _input = GetComponent<SurvivorInput>();_abilities=GetComponent<SurvivorAbilities>();
    }

    private void Update() => _moveInput = _input.Move;

    private void FixedUpdate()
    {
        Vector3 forward = _input.ExternalControl != null ? _input.ExternalControl.Forward : movementCamera.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = _input.ExternalControl != null ? Vector3.Cross(Vector3.up,forward) : movementCamera.transform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 movement = right * _moveInput.x + forward * _moveInput.y;
        movement = Vector3.ClampMagnitude(movement, 1f);

        bool locked = MovementLocked || IsRestrained || (_abilities!=null&&_abilities.MovementBlocked);
        MoveDirection = locked ? Vector3.zero : movement;
        Vector3 velocity = _body.linearVelocity;
        IsRunning = !locked && _input.Sprint && PostureSpeedMultiplier >= 1f;
        float speed = locked ? 0f : (IsRunning ? runSpeed : moveSpeed) * SpeedMultiplier * PostureSpeedMultiplier;
        velocity.x = movement.x * speed;
        velocity.z = movement.z * speed;
        _body.linearVelocity = velocity;
    }
}
