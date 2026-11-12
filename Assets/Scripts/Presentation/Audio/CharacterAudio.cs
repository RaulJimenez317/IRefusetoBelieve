using UnityEngine;
/// <summary>Actual horizontal travel and confirmed character events only; no damage or input ownership.</summary>
public sealed class CharacterAudio : MonoBehaviour
{
    public bool ReplicatedMotion,ReplicatedRunning,ReplicatedCanStep;
    public Vector3 ReplicatedVelocity;
    Rigidbody body;CapsuleCollider capsule;LocalPlayerMovement survivor;MonsterMotor monster;SurvivorAbilities ability;LocalCombat combat;MonsterAttack attack;LocalMonsterStatus status;
    AudioSource steps;SpatialGameSound spatial;GameSoundEntry foot;Vector3 previous;float timer,segmentEnd,lastMoved=-10;int slice;
    public bool Stepping=>steps!=null&&steps.isPlaying;
    public float StepVolume=>spatial!=null?spatial.BaseVolume:0;
    public int StepsPlayed {get;private set;}
    void Start()
    {
        body=GetComponent<Rigidbody>();capsule=GetComponent<CapsuleCollider>();survivor=GetComponent<LocalPlayerMovement>();monster=GetComponent<MonsterMotor>();ability=GetComponent<SurvivorAbilities>();combat=GetComponent<LocalCombat>();attack=GetComponent<MonsterAttack>();status=GetComponent<LocalMonsterStatus>();
        GameAudio.RefreshListener();
        foot=GameAudio.Library?.Get(monster!=null?GameSound.MonsterSteps:GameSound.SurvivorSteps);if(foot==null){enabled=false;return;}
        var go=new GameObject("Positional footsteps");go.transform.SetParent(transform,false);steps=go.AddComponent<AudioSource>();steps.playOnAwake=false;steps.clip=foot.clip;steps.loop=false;steps.spatialBlend=1;steps.rolloffMode=AudioRolloffMode.Logarithmic;steps.minDistance=1.2f;spatial=go.AddComponent<SpatialGameSound>();previous=body.position;
        if(combat!=null)combat.HitReceived+=Hurt;if(attack!=null)attack.SwingCommitted+=Swing;if(status!=null)status.StunStarted+=Stun;
        if(ability!=null){ability.Parried+=Parry;ability.Shot+=Shot;}
    }
    void Hurt(){GameAudio.Play(ability!=null&&ability.State.Ability==SurvivorAbilityState.Kind.Dodge?GameSound.YoungHurt:ability!=null&&ability.State.Ability==SurvivorAbilityState.Kind.Pistol?GameSound.PoliceHurt:GameSound.DuelistHurt,body.worldCenterOfMass,transform);GameAudio.Play(GameSound.MacheteHit,body.worldCenterOfMass);}
    void Swing()=>GameAudio.Play(GameSound.MonsterAttack,body.worldCenterOfMass,transform);
    void Stun(){GameAudio.Stop(GameSound.MonsterAttack,transform);GameAudio.Play(GameSound.Stunned,body.worldCenterOfMass,transform);}
    void Parry()=>GameAudio.Play(GameSound.Parry,body.worldCenterOfMass,transform);
    void Shot(){var muzzle=GetComponent<CharacterEquipment>()?.Muzzle;GameAudio.Play(GameSound.Pistol,muzzle!=null?muzzle.position:body.worldCenterOfMass);}
    void Update()
    {
        if(body==null||steps==null)return;Vector3 delta=Vector3.ProjectOnPlane(body.position-previous,Vector3.up);previous=body.position;
        var velocity=ReplicatedMotion?ReplicatedVelocity:body.linearVelocity;float speed=new Vector2(velocity.x,velocity.z).magnitude;
        var floor=transform.TransformPoint(capsule.center-Vector3.up*capsule.height*.5f);
        bool grounded=false;foreach(var hit in Physics.RaycastAll(floor+Vector3.up*.12f,Vector3.down,.26f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(!MansionWalkability.Actor(hit.collider)&&hit.normal.y>.6f){grounded=true;break;}
        bool allowed=monster!=null?monster.CanAct&&!monster.GetComponent<MonsterAttack>().MovementBlocked:combat==null||combat.CanSurvivorAct;
        if(survivor!=null&&(survivor.IsRestrained||(ability!=null&&ability.Presenting)))allowed=false;
        if(delta.sqrMagnitude>=4)lastMoved=-10;else if(delta.sqrMagnitude>.000001f)lastMoved=Time.time;
        if(ReplicatedMotion)allowed=ReplicatedCanStep;
        bool moving=allowed&&grounded&&speed>.2f&&Time.time-lastMoved<.09f;
        if(!moving){steps.Stop();timer=0;return;}
        bool running=ReplicatedMotion?ReplicatedRunning:monster!=null?monster.Running:survivor.IsRunning;
        spatial.BaseVolume=foot.volume*foot.gain*(running?2.8f:1);steps.maxDistance=running?20:12;steps.pitch=running?1.06f:1;
        steps.transform.position=floor+Vector3.up*.07f;
        if(steps.isPlaying&&steps.time>=segmentEnd)steps.Stop();timer-=Time.deltaTime;
        if(timer>0)return;
        timer=(running?.30f:.53f)*(running?6:4)/Mathf.Max(.2f,speed);
        var part=foot.steps!=null&&foot.steps.Length>0?foot.steps[slice++%foot.steps.Length]:new StepSlice{start=0,duration=Mathf.Min(.45f,foot.clip.length)};
        steps.Stop();steps.time=part.start;segmentEnd=part.start+part.duration;steps.Play();StepsPlayed++;
    }
    void OnDisable(){if(steps!=null)steps.Stop();}
    void OnDestroy(){if(combat!=null)combat.HitReceived-=Hurt;if(attack!=null)attack.SwingCommitted-=Swing;if(status!=null)status.StunStarted-=Stun;if(ability!=null){ability.Parried-=Parry;ability.Shot-=Shot;}}
}
