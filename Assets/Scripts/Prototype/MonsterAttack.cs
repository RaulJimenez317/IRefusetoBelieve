using UnityEngine;

/// <summary>One timed melee impact per animation request; existing combat owns wounds/captures.</summary>
[RequireComponent(typeof(MonsterMotor), typeof(LocalMonsterStatus))]
public sealed class MonsterAttack : MonoBehaviour
{
    [SerializeField, Min(0)] private float impactDelay = 0.3f;
    [SerializeField, Min(0.1f)] private float recovery = 1f;
    [SerializeField] private AnimationClip attackClip;
    private MonsterMotor motor;
    private MonsterInput input;
    private LocalMonsterStatus status;
    private double impactAt, readyAt, visualUntil;
    private bool pending;
    public bool Presenting => motor != null && motor.CanAct && Time.timeAsDouble < visualUntil;
    public int Requests { get; private set; }
    public LocalCombat Combat { get => motor.Combat; set => motor.Combat = value; }
    private void Awake() { motor = GetComponent<MonsterMotor>(); input = GetComponent<MonsterInput>(); status = GetComponent<LocalMonsterStatus>(); }
    public bool TryAttack()
    {
        if (!isActiveAndEnabled || !motor.CanAct || Combat == null || !Combat.State.CanAttack(Time.timeAsDouble)
            || GetComponent<MonsterAbilities>().IsBusy || Time.timeAsDouble < readyAt) return false;
        pending = true; impactAt = Time.timeAsDouble + impactDelay;
        readyAt = Time.timeAsDouble + Mathf.Max(recovery, impactDelay);
        visualUntil = Time.timeAsDouble + (attackClip != null ? attackClip.length : recovery);
        Requests++; return true;
    }
    private void Update()
    {
        if (input.AttackPressed) TryAttack();
        if (!pending) return;
        if (!motor.CanAct || status.IsStunned) { pending = false; visualUntil = 0; return; }
        if (Time.timeAsDouble < impactAt) return;
        pending = false; Combat.TryAttack();
    }
    private void OnDisable() { pending = false; visualUntil = 0; }
}
