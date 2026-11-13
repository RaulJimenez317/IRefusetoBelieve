using Fusion;
using UnityEngine;

public sealed class OnlineTrap : NetworkBehaviour
{
    [Networked] public NetworkBool Caught {get;set;}
    [Networked] public NetworkBool LeftFoot {get;set;}
    [Networked] public float Progress {get;set;}
    private BearTrap trap;private bool seen;
    public override void Spawned()
    {
        trap=GetComponent<BearTrap>();trap.PresentationOnly=!HasStateAuthority;
        if(!HasStateAuthority)GameAudio.Play(GameSound.TrapPlace,transform.position);
        if(HasStateAuthority)trap.NetworkRelease=t=>{if(Object!=null&&Object.IsValid&&Runner.IsRunning)Runner.Despawn(Object);};
    }
    public override void FixedUpdateNetwork()
    {
        if(!HasStateAuthority)return;
        Caught=trap.HasCaptive;LeftFoot=trap.CaughtLeftFoot;var survivor=OnlineWorld.Instance?.Survivor;
        Progress=Caught&&survivor!=null?survivor.GetComponent<SurvivorRestraint>().Progress:0;
    }
    public override void Render()
    {
        if(HasStateAuthority)return;
        trap.PresentRemote(Caught,Progress/TrapEscapeState.Duration,LeftFoot);
        var survivor=OnlineWorld.Instance?.Survivor;
        if(Caught&&!seen&&survivor!=null){seen=true;GameAudio.Play(GameSound.TrapCatch,trap.PressurePosition);CombatBloodEffect.Spawn(survivor.gameObject,trap.PressurePosition,Vector3.up,CombatBloodEffect.Kind.Trap);}
    }
}
