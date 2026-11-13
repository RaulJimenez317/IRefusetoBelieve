using System;
using System.Linq;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Reuses the authored shell and anchors without instantiating a second mansion.
/// OnlineRound binds its existing rules; local input/session updates stay dormant.</summary>
public sealed class OnlineWorld : MonoBehaviour
{
    public static OnlineWorld Instance {get;private set;}
    public FollowCamera Follow {get;private set;}
    public OnlineActor Survivor {get;private set;}
    public OnlineActor Monster {get;private set;}
    public bool Bound {get;private set;}
    public MansionPuzzleWorld Puzzles {get;private set;}
    public LocalSeriesSession PresentationSession {get;private set;}
    public GameObject Shell {get;private set;}
    public MansionWalkability Connectivity => initialSpawns!=null?initialSpawns.Connectivity:null;
    private Vector3 survivorPosition,monsterPosition;
    private Quaternion survivorRotation,monsterRotation;
    private MonsterDestination[] destinations;
    private RoundDaySpawns initialSpawns;
    public void Prepare(Scene scene)
    {
        Instance=this;Debug.Log("ONLINE PREPARE WORLD");
        var session=FindObjectsByType<LocalSeriesSession>(FindObjectsInactive.Include).Single(s=>s.gameObject.scene==scene);
        var root=session.RoundTemplate;
        PresentationSession=session;Shell=root;Puzzles=root.GetComponentInChildren<MansionPuzzleWorld>(true);
        var sourceSurvivor=root.GetComponentInChildren<LocalPlayerMovement>(true);
        var sourceMonster=root.GetComponentInChildren<MonsterMotor>(true);
        survivorPosition=sourceSurvivor.transform.position;survivorRotation=sourceSurvivor.transform.rotation;
        monsterPosition=sourceMonster.transform.position;monsterRotation=sourceMonster.transform.rotation;
        var sourceCamera=root.GetComponentInChildren<FollowCamera>(true);
        var cameraCopy=Instantiate(sourceCamera.gameObject,transform);
        cameraCopy.name="Owned online camera";cameraCopy.SetActive(true);Follow=cameraCopy.GetComponent<FollowCamera>();Follow.enabled=false;
        foreach(var camera in FindObjectsByType<Camera>(FindObjectsInactive.Include))if(camera.gameObject.scene==scene&&camera.gameObject!=cameraCopy)camera.enabled=false;
        sourceCamera.gameObject.SetActive(false);sourceSurvivor.gameObject.SetActive(false);sourceMonster.gameObject.SetActive(false);
        foreach(var puzzle in root.GetComponentsInChildren<MansionPuzzleWorld>(true))puzzle.enabled=false;
        foreach(var spawns in root.GetComponentsInChildren<RoundDaySpawns>(true))spawns.enabled=false;
        root.SetActive(true);
        initialSpawns=root.GetComponentInChildren<RoundDaySpawns>(true);
        destinations=root.GetComponentsInChildren<MonsterDestination>(true).OrderBy(d=>(int)d.zone).ToArray();
        var actorCamera=cameraCopy.GetComponent<Camera>();actorCamera.enabled=true;cameraCopy.tag="MainCamera";
    }
    public void SpawnActors()
    {
        Debug.Log("ONLINE SPAWN ACTORS");var session=OnlineSessionController.Instance;if(!session.IsHost || Survivor!=null)return;
        var catalog=Resources.Load<OnlineActorCatalog>("OnlineActorCatalog");
        var state=session.Snapshot;int profile=state.survivor==1?state.profileA:state.profileB;
        Physics.SyncTransforms();
        var capsule=catalog.actors[profile].GetComponent<CapsuleCollider>();
        var first=initialSpawns.survivorPoints.FirstOrDefault(p=>p!=null&&MonsterDestination.TryPosition(p.position,capsule,out _));
        if(first==null || !MonsterDestination.TryPosition(first.position,capsule,out survivorPosition))throw new InvalidOperationException("No safe authored online survivor arrival");
        survivorRotation=first.rotation;
        var survivor=session.Runner.Spawn(catalog.actors[profile],survivorPosition,survivorRotation,session.PlayerForSeat(state.survivor));
        var monster=session.Runner.Spawn(catalog.actors[3],monsterPosition,monsterRotation,session.PlayerForSeat(3-state.survivor));
        Survivor=survivor.GetComponent<OnlineActor>();Monster=monster.GetComponent<OnlineActor>();TryBind();
        session.Authority.Series.StartRound();
        session.Runner.Spawn(catalog.round);
    }
    public void TryBind()
    {
        Survivor=FindObjectsByType<OnlineActor>().FirstOrDefault(a=>a.Object!=null&&a.Object.IsValid&&!a.IsMonster);
        Monster=FindObjectsByType<OnlineActor>().FirstOrDefault(a=>a.Object!=null&&a.Object.IsValid&&a.IsMonster);
        if(Bound || Survivor==null || Monster==null)return;
        Bound=true;Debug.Log("ONLINE ACTORS BOUND");
        if(OnlineSessionController.Instance.IsHost)
        {
            var combat=Survivor.GetComponent<LocalCombat>();combat.BindOnline(Monster.transform);combat.HoldAfterCapture=true;
            Monster.GetComponent<MonsterMotor>().Combat=combat;
            // The same authored anchors and connectivity serve initial arrival and
            // later authoritative day respawns. OnlineRound initializes puzzle progress.
            if(initialSpawns==null || !initialSpawns.Prepare(combat,Survivor.GetComponent<LocalPlayerMovement>(),Monster.GetComponent<MonsterMotor>()) || !initialSpawns.PlacePrepared())
                throw new InvalidOperationException("Online initial actor placement: "+initialSpawns?.Notice);
            combat.DayRespawn=()=>{if(!initialSpawns.Place())return false;TeleportActors();return true;};
            foreach(var placed in new[]{Survivor,Monster})
            {var body=placed.GetComponent<Rigidbody>();placed.GetComponent<OnlinePhysicsTransform>().Teleport(body.position,body.rotation);}
            var abilities=Monster.GetComponent<MonsterAbilities>();abilities.BindDestinations(destinations);
            abilities.TrapFactory=(p,q,parent)=>OnlineSessionController.Instance.Runner.Spawn(Resources.Load<OnlineActorCatalog>("OnlineActorCatalog").trap,p,q).GetComponent<BearTrap>();
        }
        foreach(var actor in new[]{Survivor,Monster})if(actor.HasInputAuthority)
        {
            var sampler=OnlineSessionController.Instance.GetComponent<OnlinePlayerInput>();sampler.Actor=actor;sampler.Capture(true);
            Follow.Bind(actor.transform,actor.IsMonster?actor.transform.Find("Camera pivot"):actor.GetComponent<LocalCrouch>().CameraPivot);Follow.enabled=true;
            GameAudio.LocalActorOverride=actor.transform;GameAudio.RefreshListener();
        }
    }
    private void TeleportActors()
    {
        foreach(var actor in new[]{Survivor,Monster}){var body=actor.GetComponent<Rigidbody>();actor.GetComponent<OnlinePhysicsTransform>().Teleport(body.position,body.rotation);}
    }
    private void Update(){if(!Bound)TryBind();}
    private void OnDestroy(){if(Instance==this)Instance=null;GameAudio.LocalActorOverride=null;}
}
