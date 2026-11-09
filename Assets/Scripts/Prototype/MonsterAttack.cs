using UnityEngine;

/// <summary>One contact per animated swing. Combat remains the wound authority.</summary>
[RequireComponent(typeof(MonsterMotor), typeof(LocalMonsterStatus))]
public sealed class MonsterAttack : MonoBehaviour
{
    [SerializeField, Range(0.05f,0.95f)] private float contactNormalizedTime = .35f;
    [SerializeField, Range(.05f,.5f)] private float movementLockNormalizedTime = .28f;
    [SerializeField, Min(0)] private float movementRecovery = 1f;
    [SerializeField] private AnimationClip attackClip;
    private MonsterMotor motor;
    private MonsterInput input;
    private Animator animator;
    private double startedAt, readyAt, visualUntil, movementUntil;
    private bool pending, locked, recoveryStarted;
    private int startFrame;
    public bool Presenting => motor != null && motor.CanAct && Time.timeAsDouble < visualUntil;
    public bool MovementBlocked => motor != null && motor.CanAct && locked && (!recoveryStarted || Time.timeAsDouble < movementUntil);
    public int Requests { get; private set; }
    public LocalCombat Combat { get => motor.Combat; set => motor.Combat = value; }
    private void Awake() { motor=GetComponent<MonsterMotor>();input=GetComponent<MonsterInput>();animator=GetComponentInChildren<Animator>(); }
    public bool TryAttack()
    {
        double now=Time.timeAsDouble;
        if (!isActiveAndEnabled || !motor.CanAct || Combat==null || !Combat.State.CanAttack(now)
            || GetComponent<MonsterAbilities>().IsBusy || now<readyAt) return false;
        pending=true;locked=false;recoveryStarted=false;startedAt=now;startFrame=Time.frameCount;
        float length=attackClip!=null?attackClip.length:1f;
        visualUntil=now+length+.08f;
        readyAt=System.Math.Max(visualUntil,now+length*.5f+movementRecovery+.08f);
        Requests++;return true;
    }
    private void Update()
    {
        if(input.AttackPressed)TryAttack();
        if(!motor.CanAct){pending=false;locked=false;recoveryStarted=false;visualUntil=0;return;}
        if(!Presenting || Time.frameCount==startFrame)return;
        float progress=0;
        bool animated=false;
        if(animator!=null && animator.isActiveAndEnabled)
        {
            var current=animator.GetCurrentAnimatorStateInfo(0);
            var next=animator.GetNextAnimatorStateInfo(0);
            if(animator.IsInTransition(0) && next.IsName("Attack")){progress=next.normalizedTime;animated=true;}
            else if(current.IsName("Attack")){progress=current.normalizedTime;animated=true;}
        }
        // Non-animated fixtures still use the same clip-relative contact, never an early fixed delay.
        if(!animated && animator==null)progress=(float)((Time.timeAsDouble-startedAt)/(attackClip!=null?attackClip.length:1f));
        if(!locked && progress>=movementLockNormalizedTime)locked=true;
        // Stop at the start of the forward swing; preserve the existing recovery end.
        if(locked && !recoveryStarted && progress>=.5f){recoveryStarted=true;movementUntil=Time.timeAsDouble+movementRecovery;readyAt=System.Math.Max(readyAt,movementUntil);}
        if(pending && progress>=contactNormalizedTime){pending=false;Combat.TryAttack();}
    }
    private void OnDisable(){pending=false;locked=false;recoveryStarted=false;visualUntil=0;}
}
