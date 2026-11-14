using Fusion;
using UnityEngine;

/// <summary>Host-only existing gameplay, replicated presentation. No prediction or second damage model.</summary>
public sealed class OnlineActor : NetworkBehaviour
{
    public bool IsMonster;
    public ActorControlFrame Controls {get;}=new();
    [Networked] public int InputSamples {get;set;}
    [Networked] public float InputStamp {get;set;}
    [Networked] public Vector2 RequestedMove {get;set;}
    [Networked] public NetworkButtons PreviousButtons {get;set;}
    [Networked] public Vector3 Velocity {get;set;}
    [Networked] public Quaternion Facing {get;set;}
    [Networked] public int Flags {get;set;}
    [Networked] public int BaseState {get;set;}
    [Networked] public float BaseTime {get;set;}
    [Networked] public float BaseDuration {get;set;}
    [Networked] public int ExtraState {get;set;}
    [Networked] public float ExtraTime {get;set;}
    [Networked] public float ExtraDuration {get;set;}
    [Networked] public float ExtraWeight {get;set;}
    [Networked] public int Day {get;set;}
    [Networked] public int Hits {get;set;}
    [Networked] public int Captures {get;set;}
    [Networked] public float Cooldown {get;set;}
    [Networked] public float TrapCooldown {get;set;}
    [Networked] public float StunRemaining {get;set;}
    [Networked] public int ActiveTraps {get;set;}
    [Networked] public int SelectedZone {get;set;}
    [Networked] public int PendingZone {get;set;}
    [Networked] public float EscapeProgress {get;set;}
    [Networked] public NetworkObject TrapObject {get;set;}
    [Networked] public Vector3 Placement {get;set;}
    [Networked] public Quaternion PlacementRotation {get;set;}
    [Networked] public float PlacementFraction {get;set;}
    [Networked] public NetworkString<_128> Message {get;set;}
    public bool Flag(int bit)=>(Flags&(1<<bit))!=0;
    public int RenderSamples {get;private set;}
    private Rigidbody body;
    private Animator animator;
    private Transform visual;
    private LocalCombat combat;
    private SurvivorAbilities survivorAbility;
    private MonsterAbilities monsterAbility;
    private SurvivorRestraint restraint;
    private double receivedAt;
    private bool previousPortal;
    private bool fireEdge;
    private bool pickupEdge;private int cycleEdge;
    private NetworkObject previousTrapObject;
    public override void Spawned()
    {
        body=GetComponent<Rigidbody>();animator=GetComponentInChildren<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        survivorAbility=GetComponent<SurvivorAbilities>();monsterAbility=GetComponent<MonsterAbilities>();combat=GetComponent<LocalCombat>();
        visual=IsMonster?GetComponent<MonsterMotor>().VisualRoot:GetComponent<SurvivorPresentation>().VisualRoot;
        var si=GetComponent<SurvivorInput>();var mi=GetComponent<MonsterInput>();
        if(si!=null){si.enabled=false;si.ExternalControl=Controls;}
        if(mi!=null){mi.enabled=false;mi.ExternalControl=Controls;}
        foreach(var component in GetComponents<MonoBehaviour>())
            if(component is SurvivorAbilityHUD || component is MonsterHUD || component is CombatHUD || component is ExplorationHUD)component.enabled=false;
        if(!IsMonster)restraint=GetComponent<SurvivorRestraint>();
        if(!HasStateAuthority)
        {
            // Input ownership must not select predicted buffers: this block deliberately
            // simulates physics only on the Host, including for the Client's own actor.
            Object.ForceRemoteRenderTimeframe=true;
            Runner.SetIsSimulated(Object,false);
            body.isKinematic=true;body.interpolation=RigidbodyInterpolation.None;
            foreach(var component in GetComponents<MonoBehaviour>())
                if(component is LocalPlayerMovement || component is MonsterMotor || component is LocalCombat || component is LocalCrouch || component is SurvivorPresentation || component is SurvivorInteractor || component is SurvivorAbilities || component is SurvivorDodgeMotion || component is SurvivorAnimationDriver || component is SurvivorAbilityPresentation || component is MonsterAnimationDriver || component is MonsterAttack || component is MonsterAbilities)component.enabled=false;
            if(restraint!=null)restraint.PresentationOnly=true;
        }
        else
        {
            // Initialize the physical spawn explicitly. OnlinePhysicsTransform samples
            // the physics pose and leaves native Host interpolation untouched.
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.position=transform.position;body.rotation=transform.rotation;
            if(combat!=null)combat.HitReceived+=Hit;
            if(restraint!=null)restraint.EscapeCompleted+=TrapReleased;
            if(survivorAbility!=null){survivorAbility.Shot+=Shot;survivorAbility.Parried+=Parry;}
            var attack=GetComponent<MonsterAttack>();if(attack!=null)attack.SwingCommitted+=Swing;
            var status=GetComponent<LocalMonsterStatus>();if(status!=null)status.StunStarted+=Stun;
            if(monsterAbility!=null)monsterAbility.Teleported+=()=>GetComponent<OnlinePhysicsTransform>().Teleport(body.position,body.rotation);
        }
        OnlineWorld.Instance?.TryBind();
    }
    public override void FixedUpdateNetwork()
    {
        if(!HasStateAuthority)return;
        if(GetInput(out OnlineInput input) && Valid(input))
        {
            InputSamples++;InputStamp=input.LocalStamp;RequestedMove=input.Move;
            receivedAt=Time.unscaledTimeAsDouble;
            var pressed=input.Buttons.GetPressed(PreviousButtons);PreviousButtons=input.Buttons;
            Controls.Move=Vector2.ClampMagnitude(input.Move,1);
            Controls.Forward=Vector3.ProjectOnPlane(input.Forward,Vector3.up).normalized;
            if(Controls.Forward.sqrMagnitude<.5f)Controls.Forward=Vector3.forward;
            Controls.Sprint=input.Buttons.IsSet(OnlineButton.Sprint);Controls.Crouch=input.Buttons.IsSet(OnlineButton.Crouch);
            Controls.Held=input.Buttons.IsSet(OnlineButton.Hold);Controls.Shoulder=input.Buttons.IsSet(OnlineButton.Shoulder);
            Controls.Ability|=pressed.IsSet(OnlineButton.Ability);Controls.Attack|=pressed.IsSet(OnlineButton.Attack);
            Controls.Portal|=pressed.IsSet(OnlineButton.Portal);Controls.Trap|=pressed.IsSet(OnlineButton.Trap);
            fireEdge|=pressed.IsSet(OnlineButton.Hold);Controls.Zone=input.Zone>=0&&input.Zone<4?input.Zone:-1;
            pickupEdge|=pressed.IsSet(OnlineButton.Pickup);
            if(pressed.IsSet(OnlineButton.NextItem))cycleEdge=1;else if(pressed.IsSet(OnlineButton.PreviousItem))cycleEdge=-1;
            if(survivorAbility!=null && (input.AimOrigin-body.worldCenterOfMass).sqrMagnitude<36)
                survivorAbility.RequestedAim=new Ray(input.AimOrigin,input.AimDirection.normalized);
        }
        if(Time.unscaledTimeAsDouble-receivedAt>.25)
        {Controls.Move=Vector2.zero;Controls.Held=Controls.Sprint=Controls.Crouch=false;Controls.Ability=Controls.Attack=Controls.Portal=Controls.Trap=false;PreviousButtons=default;}
        var puzzles=OnlineRound.Instance?.World;
        if(!IsMonster && puzzles!=null && (puzzles.CodeTarget!=null||puzzles.ReplacementTarget!=null))
        {Controls.Move=Vector2.zero;Controls.Held=Controls.Sprint=Controls.Ability=false;fireEdge=pickupEdge=false;cycleEdge=0;}
        CaptureState();
    }
    private static bool Valid(OnlineInput input)
    {
        bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        return Finite(input.Move.x)&&Finite(input.Move.y)&&Finite(input.Forward.x)&&Finite(input.Forward.y)&&Finite(input.Forward.z)
            &&Finite(input.AimOrigin.x)&&Finite(input.AimOrigin.y)&&Finite(input.AimOrigin.z)&&Finite(input.AimDirection.x)&&Finite(input.AimDirection.y)&&Finite(input.AimDirection.z);
    }
    private void Update()
    {
        if(Object==null || !Object.IsValid || !HasStateAuthority)return;
        var puzzles=OnlineRound.Instance?.World;
        if(fireEdge){fireEdge=false;if(survivorAbility!=null&&survivorAbility.Aiming)survivorAbility.TryFire();else if(!IsMonster&&restraint!=null&&!restraint.IsTrapped)puzzles?.ExecuteOnline("interact",0,"");}
        if(pickupEdge){pickupEdge=false;if(!IsMonster)puzzles?.ExecuteOnline("pickup",0,"");}
        if(cycleEdge!=0){int direction=cycleEdge;cycleEdge=0;if(!IsMonster)puzzles?.ExecuteOnline("cycle",direction,"");}
        if(monsterAbility!=null)
        {
            bool portal=monsterAbility.IsPortalCasting;
            if(portal&&!previousPortal)RPC_Effect(4,body.worldCenterOfMass,Vector3.up,Vector3.zero);
            previousPortal=portal;
        }
    }
    private void CaptureState()
    {
        Velocity=body.linearVelocity;Facing=visual!=null?visual.rotation:transform.rotation;
        var state=IsMonster?GetComponent<MonsterMotor>().Combat?.State:combat?.State;
        Day=state?.Day??1;Hits=state?.HitsToday??0;Captures=state?.Captures??0;
        Flags=0;void Set(int bit,bool value){if(value)Flags|=1<<bit;}
        Set(0,IsMonster?GetComponent<MonsterMotor>().Running:animator.GetBool("IsRunning"));
        Set(1,!IsMonster&&GetComponent<LocalCrouch>().IsCrouched);Set(2,state!=null&&state.Wounded);
        Set(3,survivorAbility!=null&&survivorAbility.Aiming);Set(4,IsMonster?GetComponent<MonsterAttack>().Presenting:survivorAbility.Presenting);
        Set(5,state!=null&&state.HitsToday>=2);Set(6,state!=null&&state.CanAct);Set(7,!IsMonster&&animator.GetBool("HitReacting"));
        Set(11,IsMonster?GetComponent<MonsterMotor>().CanAct&&!GetComponent<MonsterAttack>().MovementBlocked:combat.CanSurvivorAct&&!restraint.IsTrapped&&!survivorAbility.Presenting);Set(10,Controls.Held);Set(8,monsterAbility!=null&&monsterAbility.IsPortalCasting);Set(9,monsterAbility!=null&&monsterAbility.IsTrapPlacing);
        if(monsterAbility!=null)
        {
            Cooldown=monsterAbility.PortalRemaining;TrapCooldown=monsterAbility.TrapRemaining;ActiveTraps=monsterAbility.ActiveTraps;
            SelectedZone=monsterAbility.SelectedZone;PendingZone=monsterAbility.PendingPortalZone;StunRemaining=GetComponent<LocalMonsterStatus>().Remaining;
            Placement=monsterAbility.TrapPlacementPosition;PlacementRotation=monsterAbility.TrapPlacementRotation;PlacementFraction=monsterAbility.TrapPlacementFraction;
            Message=monsterAbility.PlacementFailureMessage;
        }
        else
        {
            Cooldown=(float)survivorAbility.State.Remaining(Time.timeAsDouble);Message=survivorAbility.Notice;
            EscapeProgress=restraint.Progress;TrapObject=restraint.Trap!=null?restraint.Trap.GetComponent<NetworkObject>():null;
            // The captive's frozen root and foot anchoring must begin at the same pose.
            // Do not interpolate a remote captive from their previous running position.
            if(TrapObject!=null&&TrapObject!=previousTrapObject)GetComponent<OnlinePhysicsTransform>().Teleport(body.position,body.rotation);
            previousTrapObject=TrapObject;
        }
        var baseInfo=PresentationState(0);BaseState=baseInfo.fullPathHash;BaseTime=baseInfo.normalizedTime;BaseDuration=baseInfo.length;
        if(animator.layerCount>1){var extra=PresentationState(1);ExtraState=extra.fullPathHash;ExtraTime=extra.normalizedTime;ExtraDuration=extra.length;ExtraWeight=animator.GetLayerWeight(1);}
    }
    private AnimatorStateInfo PresentationState(int layer)
    {
        // The Host has already started blending into this state. Sending the outgoing
        // state until the blend ends adds a second transition delay on the Client.
        return !OnlineResponseSettings.LegacyTiming && animator.IsInTransition(layer)
            ?animator.GetNextAnimatorStateInfo(layer):animator.GetCurrentAnimatorStateInfo(layer);
    }
    public override void Render()
    {
        RenderSamples++;
        if(HasStateAuthority)return;
        if(visual!=null&&Quaternion.Dot(Facing,Facing)>.5f)visual.rotation=Quaternion.Slerp(visual.rotation,Facing,1-Mathf.Exp(-25*Time.deltaTime));
        if(!IsMonster)
        {
            GetComponent<LocalCrouch>().PresentRemote(Flag(1));survivorAbility.PresentRemoteAim(Flag(3));
            animator.SetFloat("Speed",new Vector2(Velocity.x,Velocity.z).magnitude);animator.SetBool("IsRunning",Flag(0));animator.SetBool("IsCrouched",Flag(1));animator.SetBool("IsInjured",Flag(2));
            animator.SetBool("Captured",Flag(5));animator.SetBool("HitReacting",Flag(7));animator.SetBool("AbilityActive",Flag(4));animator.SetInteger("AbilityKind",(int)survivorAbility.State.Ability);animator.SetBool("AbilityMoving",Velocity.sqrMagnitude>.01f);
            animator.SetLayerWeight(1,ExtraWeight);
            restraint.PresentRemote(TrapObject!=null?TrapObject.GetComponent<BearTrap>():null,EscapeProgress,Flag(10));
        }
        else {monsterAbility.RemotePortal=Flag(8);monsterAbility.RemotePlacing=Flag(9);monsterAbility.RemotePlacementPosition=Placement;monsterAbility.RemotePlacementRotation=PlacementRotation;monsterAbility.RemotePlacementFraction=PlacementFraction;
            monsterAbility.RemotePortalRemaining=Cooldown;monsterAbility.RemoteTrapRemaining=TrapCooldown;monsterAbility.RemoteZone=SelectedZone;monsterAbility.RemotePendingZone=PendingZone;monsterAbility.RemoteTrapCount=ActiveTraps;monsterAbility.RemoteNotice=Message.ToString();}
        ApplyLayer(0,BaseState,BaseTime,BaseDuration);if(animator.layerCount>1)ApplyLayer(1,ExtraState,ExtraTime,ExtraDuration);
        var pose=GetComponent<TrapCharacterPresentation>();if(pose!=null)pose.RemoteInterrupted=Flag(5)||Flag(7)||(!IsMonster&&Flag(4));
        var audio=GetComponent<CharacterAudio>();if(audio!=null){audio.ReplicatedMotion=true;audio.ReplicatedVelocity=Velocity;audio.ReplicatedRunning=Flag(0);audio.ReplicatedCanStep=Flag(11);}
    }
    private void ApplyLayer(int layer,int hash,float time,float duration)
    {
        if(hash==0)return;
        var current=animator.GetCurrentAnimatorStateInfo(layer);
        if(current.fullPathHash!=hash && (!animator.IsInTransition(layer)||animator.GetNextAnimatorStateInfo(layer).fullPathHash!=hash))animator.CrossFadeInFixedTime(hash,IsMonster?.08f:.06f,layer,time*Mathf.Max(0,duration));
    }
    private void Hit()=>RPC_Effect(0,combat.LastImpactPoint,combat.LastImpactNormal,Vector3.zero);
    private void Swing()=>RPC_Effect(1,body.worldCenterOfMass,Vector3.up,Vector3.zero);
    private void Stun()=>RPC_Effect(2,body.worldCenterOfMass,Vector3.up,Vector3.zero);
    private void Shot()=>RPC_Effect(survivorAbility.LastShotHitMonster?6:3,body.worldCenterOfMass,survivorAbility.LastShotNormal,survivorAbility.LastShotEnd);
    private void TrapReleased(Vector3 point){if(Object!=null&&Object.IsValid&&Runner.IsRunning)RPC_Effect(7,point,Vector3.up,Vector3.zero);}
    private void Parry()=>RPC_Effect(5,body.worldCenterOfMass,Vector3.up,Vector3.zero);
    public void BroadcastOccasionalSound(){if(HasStateAuthority)RPC_Effect(8,body.worldCenterOfMass,Vector3.up,Vector3.zero);}
    [Rpc(RpcSources.StateAuthority,RpcTargets.All)]
    private void RPC_Effect(int kind,Vector3 point,Vector3 normal,Vector3 end)
    {
        if(HasStateAuthority)return;
        switch(kind)
        {
            case 0: combat.PresentRemoteHit();CombatBloodEffect.Spawn(gameObject,point,normal,CombatBloodEffect.Kind.SurvivorHit);break;
            case 1: GameAudio.Play(GameSound.MonsterAttack,point,transform);break;
            case 2: GetComponent<LocalMonsterStatus>().Stun(6);break;
            case 3:
            case 6:
                survivorAbility.PresentRemoteShot(end);
                var target=OnlineWorld.Instance?.Monster;
                if(kind==6&&target!=null)CombatBloodEffect.Spawn(target.gameObject,end+normal*.015f,normal,CombatBloodEffect.Kind.MonsterShot);
                break;
            case 4: GameAudio.Play(GameSound.Portal,point);break;
            case 5: survivorAbility.PresentRemoteParry();break;
            case 7: GameAudio.Play(GameSound.TrapPlace,point);break;
            case 8: GameAudio.Play(GameSound.MonsterOccasional,point,transform);break;
        }
    }
}
