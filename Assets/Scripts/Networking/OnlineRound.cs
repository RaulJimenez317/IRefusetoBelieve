using System;
using System.Linq;
using Fusion;
using UnityEngine;

public struct OnlinePickupState : INetworkStruct
{
    public Vector3 Position;
    public Quaternion Rotation;
    public NetworkBool Active;
}

/// <summary>Host adapter for the existing puzzle, combat/day and series authorities.
/// Clients copy read models only; they never roll layouts or resolve domain rules.</summary>
public sealed class OnlineRound : NetworkBehaviour
{
    public static OnlineRound Instance {get;private set;}
    [Networked] public NetworkBool Initialized {get;set;}
    [Networked] public int Progress {get;set;}
    [Networked] public NetworkString<_8> Code {get;set;}
    [Networked] public int Route {get;set;}
    [Networked,Capacity(3)] public NetworkArray<int> Slots=>default;
    [Networked,Capacity(7)] public NetworkArray<OnlinePickupState> Pickups=>default;
    [Networked] public int Selected {get;set;}
    [Networked] public int CodeTarget {get;set;}
    [Networked] public int Replacement {get;set;}
    [Networked] public float Healing {get;set;}
    [Networked] public NetworkString<_256> Notice {get;set;}
    [Networked] public NetworkString<_128> HealingNotice {get;set;}
    [Networked] public int CombatBits {get;set;}
    [Networked] public int Day {get;set;}
    [Networked] public int Hits {get;set;}
    [Networked] public int Captures {get;set;}
    [Networked] public int PresentedDay {get;set;}
    [Networked] public double ResumeAt {get;set;}
    [Networked] public int Outcome {get;set;}
    [Networked] public int SeriesPhase {get;set;}
    [Networked] public int RoundNumber {get;set;}
    [Networked] public int SurvivorSeat {get;set;}
    [Networked] public int SeriesWinner {get;set;}
    [Networked,Capacity(3)] public NetworkArray<int> Results=>default;
    [Networked] public int ContinueVotes {get;set;}
    public MansionPuzzleWorld World {get;private set;}
    public SeriesState Series {get;private set;}
    public bool Bound {get;private set;}
    public string Failure {get;private set;}="";
    private LocalCombat combat;
    private double nextCommandWindow;
    private readonly int[] commandCounts=new int[2];
    private bool returning;
    private bool inputBlocked;
    public override void Spawned(){Instance=this;TryBind();}
    private void Update(){if(Object!=null&&Object.IsValid&&!Bound)TryBind();}
    private void LateUpdate()
    {
        if(!Bound)return;
        var sampler=OnlineSessionController.Instance.GetComponent<OnlinePlayerInput>();
        bool survivor=sampler.Actor!=null&&!sampler.Actor.IsMonster;
        bool blocked=InGameMenu.BlocksGameplay||Series.Current!=SeriesState.Phase.Playing||combat.State.Transitioning
            ||survivor&&(World.CodeTarget!=null||World.ReplacementTarget!=null);
        sampler.MenuOpen=blocked;
        if(blocked!=inputBlocked){inputBlocked=blocked;sampler.Capture(!blocked);}
    }
    private void TryBind()
    {
        if(Failure!="")return;
        var scene=OnlineWorld.Instance;if(scene==null||!scene.Bound)return;
        World=scene.Puzzles;combat=scene.Survivor.GetComponent<LocalCombat>();
        if(World==null){Failure="Falta MansionPuzzleWorld en la mansión";return;}
        World.BindOnline(combat,scene.Survivor.GetComponent<LocalPlayerMovement>(),!HasStateAuthority);
        if(HasStateAuthority)
        {
            Series=OnlineSessionController.Instance.Authority.Series;
            if(!World.Initialize(OnlineSessionController.Instance.PreviousLayout,OnlineSessionController.Instance.PreviousCode,scene.Connectivity))
            {Failure=World.Notice;Debug.LogError("Online round: "+Failure);OnlineSessionController.Instance.WorldFailed(Failure);return;}
            OnlineSessionController.Instance.RememberLayout(World.Layout,World.State.Code);
            combat.HoldAfterCapture=false;combat.State.PresentFirstDay(Time.timeAsDouble);
            Initialized=true;Capture();
        }
        else
        {
            if(!Initialized)return;
            World.PrepareReplica(Code.ToString());combat.PresentationReplica=true;
            combat.BindOnline(scene.Monster.transform);Series=new SeriesState();
        }
        Bound=true;
        OnlineSessionController.Instance.GetComponent<OnlineDiagnostics>().Phase="round-"+(HasStateAuthority?Series.Round:RoundNumber);
        World.OnlineCommand=Request;
        var facade=scene.PresentationSession;
        facade.BindOnlinePresentation(Series,combat,World,scene.Shell,OnlineSessionController.Instance.Snapshot.seat);
        facade.GetComponent<MansionRoundUI>().enabled=true;
        if(!HasStateAuthority)Read();
    }
    public override void FixedUpdateNetwork()
    {
        if(!HasStateAuthority||!Bound)return;
        if(Series.Current==SeriesState.Phase.Playing && combat.State.Winner!=LocalCombatState.Result.None
            && combat.State.CaptureVisualRemaining(Time.timeAsDouble)<=0)
        {
            Series.CompleteRound(Series.Round,combat.State.Winner==LocalCombatState.Result.Survivor?SeriesState.Role.Survivor:SeriesState.Role.Monster);
            OnlineWorld.Instance.Monster.GetComponent<MonsterMotor>().SessionLocked=true;
        }
        Capture();
    }
    private void Capture()
    {
        var state=World.State;Progress=state.PresentationBits;Code=state.Code;Route=state.EscapeRoute;
        for(int i=0;i<3;i++)Slots.Set(i,state.Slot(i).HasValue?(int)state.Slot(i).Value:-1);
        foreach(var pickup in World.Pickups)Pickups.Set((int)pickup.item,new OnlinePickupState{Position=pickup.transform.position,Rotation=pickup.transform.rotation,Active=pickup.gameObject.activeInHierarchy});
        Selected=(int)World.Selected;CodeTarget=World.TargetId(World.CodeTarget);Replacement=World.TargetId(World.ReplacementTarget);
        Healing=World.IsHealing?Mathf.Max(.0001f,World.HealingFraction):0;Notice=World.Notice;HealingNotice=World.HealingMessage;
        var c=combat.State;Day=c.Day;Hits=c.HitsToday;Captures=c.Captures;PresentedDay=c.PresentedDay;Outcome=(int)c.Winner;
        CombatBits=(c.Wounded?1:0)|(c.Transitioning?2:0);
        double remaining=c.Transitioning?c.DayTransitionRemaining(Time.timeAsDouble):c.CaptureVisualRemaining(Time.timeAsDouble);
        // Store an authority deadline, rather than a new countdown on each peer.
        ResumeAt=remaining>0?Runner.SimulationTime+remaining:0;
        SeriesPhase=(int)Series.Current;RoundNumber=Series.Round;SurvivorSeat=Series.SurvivorPlayer;SeriesWinner=Series.Winner;
        for(int i=0;i<3;i++)Results.Set(i,i<Series.Results.Count?Series.Results[i].SurvivorPlayer*10+Series.Results[i].Winner:0);
    }
    public override void Render(){if(Bound&&!HasStateAuthority)Read();}
    private void Read()
    {
        combat.State.ReadPresentation(Day,Hits,Captures,(CombatBits&1)!=0,(CombatBits&2)!=0,(LocalCombatState.Result)Outcome,PresentedDay,Math.Max(0,ResumeAt-Runner.SimulationTime),Time.timeAsDouble);
        Series.ReadPresentation((SeriesState.Phase)SeriesPhase,RoundNumber,SurvivorSeat,SeriesWinner,new[]{Results[0],Results[1],Results[2]});
        World.ReadPresentation(Progress,Route,Slots[0],Slots[1],Slots[2],Selected,CodeTarget,Replacement,Healing,Notice.ToString(),HealingNotice.ToString());
        foreach(var target in World.Pickups)
        {
            var state=Pickups[(int)target.item];
            // Parent to the round so a dropped safe reward no longer follows its hinge.
            target.transform.SetParent(World.transform,true);
            target.transform.SetPositionAndRotation(state.Position,state.Rotation);target.gameObject.SetActive(state.Active);
        }
    }
    public bool Request(string action,int value=0,string text="")
    {
        if(!Bound || Object==null||!Object.IsValid)return true;
        RPC_Command(action,value,text??"",OnlineSessionController.Instance.Snapshot.epoch);return true;
    }
    [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
    private void RPC_Command(string action,int value,string text,int epoch,RpcInfo info=default)
    {
        if(!Bound||returning||epoch!=OnlineSessionController.Instance.Snapshot.epoch||action==null||action.Length>24||text==null||text.Length>4)return;
        var session=OnlineSessionController.Instance;
        int seat=info.Source==session.PlayerForSeat(1)?1:info.Source==session.PlayerForSeat(2)?2:0;if(seat==0)return;
        if(Runner.SimulationTime>=nextCommandWindow){nextCommandWindow=Runner.SimulationTime+1;Array.Clear(commandCounts,0,2);}
        if(++commandCounts[seat-1]>20)return;
        if(action=="continue")
        {
            if(Series.Current!=SeriesState.Phase.RoundResult&&Series.Current!=SeriesState.Phase.FinalResult)return;
            ContinueVotes|=1<<(seat-1);
            if(ContinueVotes==3)
            {
                ContinueVotes=0;
                if(Series.Current==SeriesState.Phase.RoundResult&&Series.Winner!=0){Series.Continue();Capture();}
                else {returning=true;session.ContinueOnlineSeries();}
            }
            return;
        }
        if(seat!=Series.SurvivorPlayer||Series.Current!=SeriesState.Phase.Playing)return;
        var keypad=World.CodeTarget;bool accepted=World.ExecuteOnline(action,value,text);
        if(action=="code"&&keypad!=null)RPC_CodeFeedback(seat,accepted,World.TargetId(keypad));
    }
    [Rpc(RpcSources.StateAuthority,RpcTargets.All)]
    private void RPC_CodeFeedback(int seat,bool accepted,int target)
    {
        if(OnlineSessionController.Instance.Snapshot.seat!=seat)return;
        MansionRoundUI.Instance?.PresentCodeFeedback(accepted);
        if(!HasStateAuthority&&!accepted)World?.Target(target)?.GetComponent<MansionKeypadAudio>()?.Result(false);
    }
    public override void Despawned(NetworkRunner runner,bool hasState){if(Instance==this)Instance=null;}
}
