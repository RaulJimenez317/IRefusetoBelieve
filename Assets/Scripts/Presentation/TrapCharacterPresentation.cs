using System.Collections.Generic;
using UnityEngine;

/// <summary>Provisional procedural kneel/reach/recoil. Restores Animator bones every frame; never moves physics.</summary>
[DefaultExecutionOrder(200)]
public sealed class TrapCharacterPresentation : MonoBehaviour
{
    private struct Pose {public Vector3 position;public Quaternion rotation;}
    private readonly Dictionary<Transform,Pose> restored=new();
    private Animator animator;private SurvivorRestraint restraint;private MonsterAbilities monster;private LocalMonsterStatus stun;
    private SurvivorAbilityPresentation reactions;private SurvivorAbilities ability;private LocalCrouch crouch;
    private Vector3 leftAnchor,rightAnchor,previewStart;private bool wasWorking,wasPlacing;private float weight,effortBlend;
    private GameObject preview;
    public float PoseWeight=>weight;
    public bool HandBusy=>weight>.03f;
    public bool PreviewVisible=>preview!=null;
    private void Awake(){restraint=GetComponent<SurvivorRestraint>();monster=GetComponent<MonsterAbilities>();stun=GetComponent<LocalMonsterStatus>();reactions=GetComponent<SurvivorAbilityPresentation>();ability=GetComponent<SurvivorAbilities>();crouch=GetComponent<LocalCrouch>();}
    private void Restore(){foreach(var p in restored)if(p.Key!=null){p.Key.localPosition=p.Value.position;p.Key.localRotation=p.Value.rotation;}restored.Clear();}
    private void Update()=>Restore();
    private void Remember(Transform bone){if(bone!=null&&!restored.ContainsKey(bone))restored.Add(bone,new Pose{position=bone.localPosition,rotation=bone.localRotation});}
    private Transform Bone(HumanBodyBones bone)=>animator.GetBoneTransform(bone);
    private void Rotate(Transform bone,Vector3 euler){if(bone==null)return;Remember(bone);bone.localRotation*=Quaternion.Euler(euler);}
    public bool RemoteInterrupted;
    private void LateUpdate()
    {
        if(restraint==null)restraint=GetComponent<SurvivorRestraint>();
        bool interrupted=RemoteInterrupted || stun!=null&&stun.IsStunned || reactions!=null&&(reactions.Captured||reactions.ReactingToHit) || ability!=null&&ability.Presenting;
        bool trapped=restraint!=null&&restraint.IsTrapped;
        bool placing=monster!=null&&monster.IsTrapPlacing;
        if(interrupted){weight=effortBlend=0;wasWorking=false;wasPlacing=false;ClearPreview();return;}
        bool working=trapped||placing;
        weight=Mathf.MoveTowards(weight,working?1:0,Time.deltaTime*6);
        if(weight<=0){effortBlend=0;wasWorking=false;wasPlacing=false;ClearPreview();return;}
        var current=GetComponentInChildren<Animator>();if(current==null||!current.isHuman)return;
        if(current!=animator){Restore();animator=current;wasWorking=false;}
        var left=Bone(HumanBodyBones.LeftFoot);var right=Bone(HumanBodyBones.RightFoot);if(left==null||right==null)return;
        if(working&&!wasWorking)
        {
            leftAnchor=trapped?GroundAnchor(left,HumanBodyBones.LeftFoot):left.position;
            rightAnchor=trapped?GroundAnchor(right,HumanBodyBones.RightFoot):right.position;
        }
        wasWorking=working;
        // During recovery, follow locomotion's current foot locations rather than anchoring the player to the old trap.
        Vector3 leftTarget=trapped?leftAnchor:left.position,rightTarget=trapped?rightAnchor:right.position;
        bool effort=trapped&&restraint.IsEscaping;
        effortBlend=Mathf.MoveTowards(effortBlend,effort?1:0,Mathf.Min(Time.deltaTime,.05f)*5);
        float pulse=Mathf.Sin(Time.time*11)*.025f*effortBlend;
        float drop=placing?.42f:Mathf.Lerp(.12f,.38f,effortBlend);
        if(crouch!=null&&crouch.IsCrouched)drop=Mathf.Lerp(.02f,.08f,effortBlend);
        if(trapped)drop=Mathf.Max(drop,.02f+Mathf.Max(RequiredDrop(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,leftTarget),RequiredDrop(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,rightTarget)));
        var hips=Bone(HumanBodyBones.Hips);Remember(hips);hips.position-=Vector3.up*(drop+pulse)*weight;
        Rotate(Bone(HumanBodyBones.Spine),new Vector3((placing?22:Mathf.Lerp(9,25,effortBlend))*weight,0,0));
        var chest=Bone(HumanBodyBones.Chest);Rotate(chest,new Vector3((placing?10:Mathf.Lerp(4,12,effortBlend))*weight,0,0));
        Solve(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,leftTarget);
        Solve(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,rightTarget);
        if(trapped){LevelFoot(HumanBodyBones.LeftFoot,HumanBodyBones.LeftToes);LevelFoot(HumanBodyBones.RightFoot,HumanBodyBones.RightToes);}
        Vector3 hands;
        if(placing)
        {
            if(!wasPlacing)previewStart=transform.position+animator.transform.forward*.65f-Vector3.up*.35f;
            var library=Resources.Load<CombatEquipmentLibrary>("CombatEquipment");
            if(preview==null&&library!=null&&library.trap!=null)preview=Instantiate(library.trap,transform.parent);
            float t=Mathf.SmoothStep(0,1,monster.TrapPlacementFraction);
            hands=Vector3.Lerp(previewStart,monster.TrapPlacementPosition,t)+Vector3.up*.16f;
            if(preview!=null)preview.transform.SetPositionAndRotation(hands-Vector3.up*.16f,monster.TrapPlacementRotation);
        }
        else{ClearPreview();hands=restraint!=null&&restraint.Trap!=null?restraint.Trap.PressurePosition+Vector3.up*.14f:transform.position-Vector3.up*.4f;}
        wasPlacing=placing;
        Rotate(Bone(HumanBodyBones.LeftLowerArm),new Vector3(-18*weight*(1-effortBlend),0,0));Rotate(Bone(HumanBodyBones.RightLowerArm),new Vector3(-18*weight*(1-effortBlend),0,0));
        if(effortBlend>0||placing)
        {
            Vector3 side=animator.transform.right*.12f;
            Solve(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,hands-side,placing?1:effortBlend);
            Solve(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,hands+side,placing?1:effortBlend);
        }
    }
    private Vector3 GroundAnchor(Transform foot,HumanBodyBones id)
    {
        var capsule=GetComponent<CapsuleCollider>();var body=GetComponent<Rigidbody>();
        Vector3 correction=body!=null?body.position-transform.position:Vector3.zero;
        Vector3 target=foot.position+correction;
        // A captured sprint may have an airborne ankle far ahead of the pelvis. Settle into a reachable stance.
        Vector3 centre=body!=null?body.position:transform.position;
        Vector3 offset=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(target-centre,Vector3.up),.28f);
        target.x=centre.x+offset.x;target.z=centre.z+offset.z;
        float floorY=transform.TransformPoint(capsule.center-Vector3.up*capsule.height*.5f).y+correction.y;
        RaycastHit? floor=null;
        foreach(var hit in Physics.RaycastAll(new Vector3(target.x,floorY+.55f,target.z),Vector3.down,.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(hit.normal.y>.65f&&hit.collider.GetComponentInParent<LocalPlayerMovement>()==null&&hit.collider.GetComponentInParent<MonsterMotor>()==null&&(!floor.HasValue||hit.distance<floor.Value.distance))floor=hit;
        float bottom=(id==HumanBodyBones.LeftFoot?animator.leftFeetBottomHeight:animator.rightFeetBottomHeight)*Mathf.Abs(animator.transform.lossyScale.y);
        target.y=(floor.HasValue?floor.Value.point.y:floorY)+bottom;
        return target;
    }
    private float RequiredDrop(HumanBodyBones upperId,HumanBodyBones lowerId,HumanBodyBones endId,Vector3 target)
    {
        var upper=Bone(upperId);var lower=Bone(lowerId);var end=Bone(endId);if(upper==null||lower==null||end==null)return 0;
        float reach=Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,end.position)-.02f;
        float horizontal=Vector3.ProjectOnPlane(target-upper.position,Vector3.up).sqrMagnitude;
        float vertical=Mathf.Sqrt(Mathf.Max(0,reach*reach-horizontal));
        return Mathf.Max(0,upper.position.y-target.y-vertical);
    }
    private void LevelFoot(HumanBodyBones footId,HumanBodyBones toesId)
    {
        var foot=Bone(footId);var toes=Bone(toesId);if(foot==null||toes==null)return;
        Vector3 along=toes.position-foot.position,flat=Vector3.ProjectOnPlane(along,Vector3.up);
        if(along.sqrMagnitude<.00001f||flat.sqrMagnitude<.00001f)return;
        Remember(foot);foot.rotation=Quaternion.Slerp(foot.rotation,Quaternion.FromToRotation(along,flat)*foot.rotation,weight);
    }
    private void Solve(HumanBodyBones upperId,HumanBodyBones lowerId,HumanBodyBones endId,Vector3 target,float strength=1)
    {
        var upper=Bone(upperId);var lower=Bone(lowerId);var end=Bone(endId);if(upper==null||lower==null||end==null)return;
        Remember(upper);Remember(lower);Remember(end);var endRotation=end.rotation;
        Vector3 a=upper.position,b=lower.position,c=end.position;float l1=Vector3.Distance(a,b),l2=Vector3.Distance(b,c);if(l1<.001f||l2<.001f)return;
        Vector3 delta=target-a;float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.001f);var direction=delta.sqrMagnitude>.000001f?delta.normalized:Vector3.down;
        var bend=Vector3.ProjectOnPlane(b-a,direction);if(bend.sqrMagnitude<.00001f)bend=Vector3.ProjectOnPlane(animator.transform.forward,direction);if(bend.sqrMagnitude<.00001f)bend=Vector3.ProjectOnPlane(Vector3.right,direction);bend.Normalize();
        float cos=Mathf.Clamp((l1*l1+d*d-l2*l2)/(2*l1*d),-1,1);Vector3 knee=a+direction*l1*cos+bend*l1*Mathf.Sqrt(Mathf.Max(0,1-cos*cos));
        upper.rotation=Quaternion.Slerp(upper.rotation,Quaternion.FromToRotation(b-a,knee-a)*upper.rotation,weight*strength);
        lower.rotation=Quaternion.Slerp(lower.rotation,Quaternion.FromToRotation(end.position-lower.position,target-lower.position)*lower.rotation,weight*strength);
        end.rotation=endRotation;
    }
    private void ClearPreview(){if(preview!=null)Destroy(preview);preview=null;}
    private void OnDisable(){Restore();ClearPreview();weight=effortBlend=0;wasWorking=false;wasPlacing=false;}
}
