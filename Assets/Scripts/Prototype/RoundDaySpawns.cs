using System;
using System.Linq;
using UnityEngine;

/// <summary>Dedicated, editor-authored standing anchors. Never reuses item supports as actor spawns.</summary>
public sealed class RoundDaySpawns : MonoBehaviour
{
    public Transform[] survivorPoints = Array.Empty<Transform>();
    private LocalCombat combat;
    private LocalPlayerMovement survivor;
    private MonsterMotor monster;
    private Vector3 monsterFloor;
    private Quaternion monsterRotation;
    private Transform previous;
    private Transform[] preparedPoints;
    public MansionWalkability Connectivity {get;private set;}
    public string Notice { get; private set; } = "";
    public bool Prepare(LocalCombat roundCombat,LocalPlayerMovement actor,MonsterMotor opponent)
    {
        combat=roundCombat;survivor=actor;monster=opponent;
        var mc=monster.GetComponent<CapsuleCollider>();var mb=monster.GetComponent<Rigidbody>();
        monsterFloor=mb.position+mc.center-Vector3.up*(mc.height*.5f-.06f);
        monsterRotation=mb.rotation;
        preparedPoints=survivorPoints.Length>=2?ValidPoints():Array.Empty<Transform>();
        if(preparedPoints.Length==0 || !MonsterDestination.TryPosition(monsterFloor,mc,out _))
        { Notice="Spawns diarios sin suelo, espacio o conectividad válidos";return false; }
        combat.DayRespawn=Place;
        return true;
    }
    private Transform[] ValidPoints()
    {
        Physics.SyncTransforms();
        var capsule=survivor.GetComponent<CapsuleCollider>();
        var world=GetComponentInParent<MansionPuzzleWorld>();
        var walk=new MansionWalkability(monsterFloor,world!=null?world.navigationBounds:null);
        Connectivity=walk;
        return survivorPoints.Where(t=>t!=null && t.position.y>3 && walk.CanReach(t.position)
            && MonsterDestination.TryPosition(t.position,capsule,out _)).ToArray();
    }
    // Online initial placement follows Prepare synchronously. Reuse that exact scan;
    // ordinary day respawns still revalidate connectivity through parameterless Place.
    public bool PlacePrepared()
    {
        var candidates=preparedPoints;preparedPoints=null;
        return candidates!=null&&Place(candidates);
    }
    public bool Place()=>Place(ValidPoints());
    private bool Place(Transform[] candidates)
    {
        if(candidates.Length>1)candidates=candidates.Where(t=>t!=previous).ToArray();
        if(candidates.Length==0)
        { Notice="No hay una llegada diaria segura. Reinicia la ronda tras revisar los spawns.";Debug.LogError(Notice,this);return false; }
        var chosen=candidates[UnityEngine.Random.Range(0,candidates.Length)];
        if(!MonsterDestination.TryPosition(chosen.position,survivor.GetComponent<CapsuleCollider>(),out var position))return false;
        // Validate the monster after the survivor vacates their old location, in the same synchronous transaction.
        var sb=survivor.GetComponent<Rigidbody>();var oldPosition=sb.position;var oldRotation=sb.rotation;var oldVelocity=sb.linearVelocity;
        Teleport(sb,position,chosen.rotation);Physics.SyncTransforms();
        if(!MonsterDestination.TryPosition(monsterFloor,monster.GetComponent<CapsuleCollider>(),out var monsterPosition))
        { Teleport(sb,oldPosition,oldRotation);sb.linearVelocity=oldVelocity;Physics.SyncTransforms();Notice="Llegada del monstruo bloqueada";return false; }
        Teleport(monster.GetComponent<Rigidbody>(),monsterPosition,monsterRotation);
        previous=chosen;Physics.SyncTransforms();return true;
    }
    private static void Teleport(Rigidbody body,Vector3 position,Quaternion rotation)
    { body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.position=position;body.rotation=rotation; }
    private void OnDrawGizmosSelected()
    { Gizmos.color=new Color(.66f,.54f,.31f);foreach(var t in survivorPoints)if(t!=null){Gizmos.DrawWireSphere(t.position+Vector3.up,.5f);Gizmos.DrawRay(t.position+Vector3.up,t.forward);} }
}
