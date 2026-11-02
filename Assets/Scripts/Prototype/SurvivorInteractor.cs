using System;
using UnityEngine;

/// <summary>Requests only. Future targets/inventory subscribe without owning input.</summary>
[RequireComponent(typeof(SurvivorInput))]
public sealed class SurvivorInteractor : MonoBehaviour
{
    public event Action PickupRequested, InteractionRequested, AbilityRequested;
    public event Action<float> SelectionRequested;
    private SurvivorInput input;
    private void Awake() => input = GetComponent<SurvivorInput>();
    private void Update()
    {
        var restraint = GetComponent<SurvivorRestraint>();
        if (restraint != null && restraint.IsTrapped) return;
        if (input.PickupPressed) PickupRequested?.Invoke();
        if (input.InteractPressed) InteractionRequested?.Invoke();
        if (input.AbilityPressed) AbilityRequested?.Invoke();
        if (input.SelectionDelta != 0) SelectionRequested?.Invoke(input.SelectionDelta);
    }
}
