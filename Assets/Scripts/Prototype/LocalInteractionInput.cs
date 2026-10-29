using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LocalInteractionInput : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private LocalExploration exploration;
    private InputAction _interact;

    private void Awake()
    {
        if (inputActions != null && exploration != null)
            _interact = inputActions.FindAction("Player/Interact", false);
        if (_interact != null) return;
        Debug.LogError("LocalInteractionInput: falta Player/Interact o el recorrido.", this);
        enabled = false;
    }

    private void OnEnable() => _interact?.Enable();
    private void OnDisable() => _interact?.Disable();

    private void Update()
    {
        // Respond on press, independently of the existing action's Hold interaction.
        if (_interact != null && _interact.WasPressedThisFrame()) exploration.TryInteract();
    }
}
