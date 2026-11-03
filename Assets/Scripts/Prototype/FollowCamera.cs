using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keeps the test camera behind and above its target.
/// </summary>
public sealed class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new(0f, 7f, -8f);
    [SerializeField] private float followSharpness = 8f;
    [SerializeField] private float lookHeight = 0.7f;

    [Header("Optional mansion camera (off in earlier scenes)")]
    [SerializeField] private bool thirdPerson;
    [SerializeField] private Transform posturePivot;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private float distance = 3.5f;
    [SerializeField] private float pitch = 15f;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float stickDegreesPerSecond = 100f;
    [SerializeField] private float collisionRadius = 0.3f;
    [SerializeField] private LayerMask obstructionMask = ~0;

    private SurvivorInput _survivorInput;
    private MonsterInput _monsterInput;
    private float _yaw;
    private float _currentDistance;
    private Renderer[] _targetRenderers;
    private bool[] _originalRenderingOff;

    public void Bind(Transform newTarget, Transform pivot)
    {
        bool wasEnabled = enabled;
        enabled = false; target = newTarget; posturePivot = pivot;
        if (wasEnabled) enabled = true;
    }

    private void OnEnable()
    {
        if (!thirdPerson) return;
        _yaw = transform.eulerAngles.y;
        _currentDistance = distance;
        _targetRenderers = target != null ? target.GetComponentsInChildren<Renderer>() : new Renderer[0];
        _originalRenderingOff = new bool[_targetRenderers.Length];
        for (int i = 0; i < _targetRenderers.Length; i++) _originalRenderingOff[i] = _targetRenderers[i].forceRenderingOff;
        // The target owns its input; the camera only consumes look intent.
        _survivorInput = target != null ? target.GetComponent<SurvivorInput>() : null;
        _monsterInput = target != null ? target.GetComponent<MonsterInput>() : null;
    }

    private void OnDisable()
    {

        if (_targetRenderers != null)
            for (int i = 0; i < _targetRenderers.Length; i++)
                if (_targetRenderers[i] != null) _targetRenderers[i].forceRenderingOff = _originalRenderingOff[i];
    }

    private void Update()
    {
        if (!thirdPerson || !Application.isFocused || (_survivorInput == null && _monsterInput == null)) return;
        Vector2 look = _survivorInput != null ? _survivorInput.Look : _monsterInput.Look;
        bool stick = _survivorInput != null && _survivorInput.LookingWithGamepad;
        // Mouse look is free; scroll is reserved for inventory selection.

        float factor = (stick ? stickDegreesPerSecond * Time.deltaTime : mouseSensitivity) * LocalGamePreferences.LookMultiplier;
        _yaw = Mathf.Repeat(_yaw + look.x * factor, 360f);
        pitch = Mathf.Clamp(pitch - look.y * factor, -15f, 55f);
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (thirdPerson)
        {
            Vector3 pivot = posturePivot != null ? posturePivot.position : target.position + Vector3.up * lookHeight;
            Quaternion rotation = Quaternion.Euler(pitch, _yaw, 0f);
            Vector3 backward = rotation * Vector3.back;
            float safeDistance = distance;
            foreach (var hit in Physics.SphereCastAll(pivot, collisionRadius, backward, distance,
                         obstructionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(target)) continue;
                safeDistance = Mathf.Min(safeDistance, Mathf.Max(0f, hit.distance - 0.05f));
            }
            // Pull in immediately; smooth only recovery, never interpolate through a wall.
            _currentDistance = safeDistance < _currentDistance ? safeDistance
                : Mathf.Lerp(_currentDistance, safeDistance, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            transform.SetPositionAndRotation(pivot + backward * _currentDistance, rotation);
            // Presentation fallback inside the provisional capsule, not a stealth/gameplay state.
            for (int i = 0; i < _targetRenderers.Length; i++)
                if (_targetRenderers[i] != null) _targetRenderers[i].forceRenderingOff = _originalRenderingOff[i] || _currentDistance < 0.8f;
            return;
        }

        float followFactor = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, target.position + offset, followFactor);
        transform.LookAt(target.position + Vector3.up * lookHeight);
    }
}
