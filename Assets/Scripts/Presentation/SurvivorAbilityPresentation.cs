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
    private LocalCombat combat;
    private double hitUntil;
    private int hitDay, suppressedUse = -1;
    private SurvivorAbilityState suppressedState;
    private bool restartHit;
    public bool Captured => combat!=null && combat.State!=null && combat.State.HitsToday>=2 && combat.State.Captures>0
        && (combat.State.Transitioning || combat.State.Winner==LocalCombatState.Result.Monster);
    public bool ReactingToHit => !Captured && ability != null && ability.State == suppressedState && combat != null && combat.State != null
        && combat.State.Day == hitDay && Time.timeAsDouble < hitUntil;
    private void Awake() { ability = GetComponent<SurvivorAbilities>(); body = GetComponent<Rigidbody>(); combat = GetComponent<LocalCombat>(); }
    private void OnEnable() { if(combat != null) combat.HitReceived += OnHit; }
    private void OnHit()
    {
        if(Captured)
        {
            hitUntil=0;restartHit=false;suppressedUse=ability.State.Uses;suppressedState=ability.State;
            return;
        }
        if(ability.AnimationSet == null || ability.AnimationSet.hit == null)return;
        hitUntil = Time.timeAsDouble + ability.AnimationSet.hit.length;
        hitDay = combat.State.Day;
        suppressedUse = ability.State.Uses;
        suppressedState = ability.State; restartHit = true;
    }
    private void Update()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
            layer = animator != null ? animator.GetLayerIndex("Abilities") : -1;
        }
        if (animator == null || animator.runtimeAnimatorController == null) return;
        bool captured=Captured;
        bool reacting = ReactingToHit;
        bool presenting = !captured && ability.Presenting && (ability.State.Ability==SurvivorAbilityState.Kind.Pistol || !(ability.State == suppressedState && ability.State.Uses == suppressedUse)) && !reacting;
        // An empty Humanoid override state can still suppress the final base-layer pose.
        // Keep the layer completely out of the blend while locomotion owns presentation.
        if (layer >= 0) animator.SetLayerWeight(layer, captured || presenting || reacting ? 1f : 0f);
        animator.SetBool("Captured",captured);
        animator.SetBool("HitReacting", reacting);
        if(restartHit && layer >= 0)
        {
            if(animator.GetCurrentAnimatorStateInfo(layer).IsName("Hit")) animator.Play("Abilities.Hit",layer,0f);
            restartHit = false;
        }
        animator.SetBool("AbilityActive", presenting);
        animator.SetInteger("AbilityKind", (int)ability.State.Ability);
        var v = body.linearVelocity;
        animator.SetBool("AbilityMoving", v.x * v.x + v.z * v.z > 0.01f);
    }
    private void OnDisable()
    {
        if(combat != null)combat.HitReceived -= OnHit;
        hitUntil = 0; suppressedUse = -1; suppressedState = null; restartHit = false;
        if (animator == null) return;
        if (layer >= 0) animator.SetLayerWeight(layer, 0f);
        animator.SetBool("AbilityActive", false);
        animator.SetBool("HitReacting", false);
        animator.SetBool("Captured", false);
    }
}
