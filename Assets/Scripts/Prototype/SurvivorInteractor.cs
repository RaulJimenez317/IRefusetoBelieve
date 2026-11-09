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
        var ability=GetComponent<SurvivorAbilities>();
        if(input.AbilityPressed){AbilityRequested?.Invoke();return;}
        if(ability!=null&&ability.Aiming){if(input.InteractPressed)ability.TryFire();return;}
        if (input.PickupPressed) PickupRequested?.Invoke();
        if (input.InteractPressed) InteractionRequested?.Invoke();
        if (input.SelectionDelta != 0) SelectionRequested?.Invoke(input.SelectionDelta);
    }
}
