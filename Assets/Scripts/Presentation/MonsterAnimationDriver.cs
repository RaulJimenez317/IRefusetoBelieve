using UnityEngine;

/// <summary>Presentation only. Root motion never drives the physical root.</summary>
public sealed class MonsterAnimationDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private AnimationClip hitClip;
    private Rigidbody body;
    private MonsterMotor motor;
    private MonsterAttack attack;
    private LocalMonsterStatus status;
    private string current;
    private bool wasStunned;
    private double reactionUntil;
    private int attacks;
    private void Awake() { body = GetComponent<Rigidbody>(); motor = GetComponent<MonsterMotor>(); attack = GetComponent<MonsterAttack>(); status = GetComponent<LocalMonsterStatus>(); }
    private void LateUpdate()
    {
        if (animator == null) return;
        bool stunned = status.IsStunned;
        if (stunned && !wasStunned) reactionUntil = Time.timeAsDouble + Mathf.Min(status.Remaining, hitClip != null ? hitClip.length : 0);
        wasStunned = stunned;
        var v = body.linearVelocity; float speed = new Vector2(v.x, v.z).magnitude;
        string next = stunned ? (Time.timeAsDouble < reactionUntil ? "Hit" : "Stunned")
            : attack.Presenting ? "Attack" : speed < 0.1f ? "Idle" : motor.Running ? "Run" : "Walk";
        bool restart = next == "Attack" && attacks != attack.Requests;
        attacks = attack.Requests;
        if (next == current && !restart) return;
        current = next; animator.CrossFadeInFixedTime(next, 0.08f, 0, 0);
    }
}
