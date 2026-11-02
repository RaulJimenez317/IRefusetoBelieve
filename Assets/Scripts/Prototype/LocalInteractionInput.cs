using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LocalInteractionInput : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private LocalExploration exploration;
    private SurvivorInput _input;

    private void Awake() => _input = GetComponent<SurvivorInput>();
    private void Update()
    {
        if (_input == null || exploration == null) return;
        var restraint = GetComponent<SurvivorRestraint>();
        if (restraint != null && restraint.IsTrapped) return;
        var target = exploration.GetTarget();
        if ((_input.PickupPressed && target == LocalExploration.Target.Key)
            || (_input.InteractPressed && target != LocalExploration.Target.Key)) exploration.TryInteract();
    }
}
