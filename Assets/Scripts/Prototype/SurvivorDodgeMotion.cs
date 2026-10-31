using UnityEngine;

/// <summary>Finite physical velocity override after the existing motor, with a swept capsule guard.</summary>
[DefaultExecutionOrder(200)]
[RequireComponent(typeof(SurvivorAbilities), typeof(Rigidbody), typeof(CapsuleCollider))]
public sealed class SurvivorDodgeMotion : MonoBehaviour
{
    private SurvivorAbilities ability;
    private Rigidbody body;
    private CapsuleCollider capsule;
    private void Awake() { ability = GetComponent<SurvivorAbilities>(); body = GetComponent<Rigidbody>(); capsule = GetComponent<CapsuleCollider>(); }
    private void FixedUpdate()
    {
        if (!ability.Allowed || ability.State.Ability != SurvivorAbilityState.Kind.Dodge || !ability.State.Active(Time.timeAsDouble)) return;
        Vector3 direction = ability.DodgeDirection;
        float distance = ability.DodgeSpeed * Time.fixedDeltaTime;
        Vector3 center = transform.TransformPoint(capsule.center);
        float half = Mathf.Max(0, capsule.height / 2 - capsule.radius);
        foreach (var hit in Physics.CapsuleCastAll(center - transform.up * half, center + transform.up * half, capsule.radius * 0.98f,
                     direction, distance + 0.03f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(transform)) distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - 0.03f));
        var velocity = direction * (distance / Time.fixedDeltaTime);
        velocity.y = body.linearVelocity.y;
        body.linearVelocity = velocity;
    }
}
