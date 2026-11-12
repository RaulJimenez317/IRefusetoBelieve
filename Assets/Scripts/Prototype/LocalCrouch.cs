using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Local prototype posture. No role restrictions, stealth or networking rules.</summary>
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CapsuleCollider), typeof(LocalPlayerMovement))]
public sealed class LocalCrouch : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private Transform visual;
    [SerializeField] private bool scaleProvisionalVisual = true;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float crouchedHeight = 1.1f;
    [SerializeField, Range(0.1f, 1f)] private float speedFactor = 0.6f;
    private CapsuleCollider _capsule;
    private LocalPlayerMovement _movement;
    private SurvivorInput _input;
    private float _standingHeight;
    private Vector3 _standingCenter, _visualScale, _visualPosition, _pivotPosition;
    public bool IsCrouched { get; private set; }
    public Transform CameraPivot => cameraPivot;

    private void Awake()
    {
        _input = GetComponent<SurvivorInput>();
        _capsule = GetComponent<CapsuleCollider>();
        _movement = GetComponent<LocalPlayerMovement>();
        _standingHeight = _capsule.height; _standingCenter = _capsule.center;
        if (visual != null) { _visualScale = visual.localScale; _visualPosition = visual.localPosition; }
        if (cameraPivot != null) _pivotPosition = cameraPivot.localPosition;
    }

    private void OnDisable()
    {
        if (_capsule != null && CanStand()) Apply(false);
    }

    private void Update()
    {
        if (_movement.IsRestrained) return;
        bool requested = _input != null && _input.Crouch;
        if (!requested && IsCrouched && !CanStand()) requested = true;
        Apply(requested);
    }

    private bool CanStand()
    {
        Vector3 center = transform.TransformPoint(_standingCenter);
        float radius = _capsule.radius * 0.98f;
        float half = _standingHeight / 2 - _capsule.radius;
        foreach (var collider in Physics.OverlapCapsule(center - transform.up * half, center + transform.up * half,
                     radius, ~0, QueryTriggerInteraction.Ignore))
            if (!collider.transform.IsChildOf(transform)) return false;
        return true;
    }

    public void PresentRemote(bool crouched) { if(!enabled)Apply(crouched); }
    private void Apply(bool crouched)
    {
        IsCrouched = crouched;
        float height = crouched ? Mathf.Max(crouchedHeight, _capsule.radius * 2) : _standingHeight;
        float drop = (_standingHeight - height) / 2;
        _capsule.height = height; _capsule.center = _standingCenter - Vector3.up * drop;
        _movement.PostureSpeedMultiplier = crouched ? speedFactor : 1f;
        if (visual != null && scaleProvisionalVisual)
        {
            visual.localScale = Vector3.Scale(_visualScale, new Vector3(1, height / _standingHeight, 1));
            visual.localPosition = _visualPosition - Vector3.up * drop;
        }
        if (cameraPivot != null) cameraPivot.localPosition = _pivotPosition - Vector3.up * (drop * 1.8f);
    }
}
