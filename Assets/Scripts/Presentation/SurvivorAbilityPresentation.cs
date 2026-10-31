using UnityEngine;

/// <summary>Drives only the extra ability layer; never applies root motion or damage.</summary>
[DefaultExecutionOrder(110)]
[RequireComponent(typeof(SurvivorAbilities))]
public sealed class SurvivorAbilityPresentation : MonoBehaviour
{
    private SurvivorAbilities ability;
    private Animator animator;
    private Rigidbody body;
    private int layer = -1;
    private void Awake() { ability = GetComponent<SurvivorAbilities>(); body = GetComponent<Rigidbody>(); }
    private void Update()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
            layer = animator != null ? animator.GetLayerIndex("Abilities") : -1;
        }
        if (animator == null || animator.runtimeAnimatorController == null) return;
        bool presenting = ability.Presenting;
        // An empty Humanoid override state can still suppress the final base-layer pose.
        // Keep the layer completely out of the blend while locomotion owns presentation.
        if (layer >= 0) animator.SetLayerWeight(layer, presenting ? 1f : 0f);
        animator.SetBool("AbilityActive", presenting);
        animator.SetInteger("AbilityKind", (int)ability.State.Ability);
        var v = body.linearVelocity;
        animator.SetBool("AbilityMoving", v.x * v.x + v.z * v.z > 0.01f);
    }
    private void OnDisable()
    {
        if (animator == null) return;
        if (layer >= 0) animator.SetLayerWeight(layer, 0f);
        animator.SetBool("AbilityActive", false);
    }
}
