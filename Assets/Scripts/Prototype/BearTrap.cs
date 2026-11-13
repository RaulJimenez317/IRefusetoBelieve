using System.Collections.Generic;
using UnityEngine;

/// <summary>Single-use trap. Its broad trigger only finds candidates for narrow ground/sole contact.</summary>
public sealed class BearTrap : MonoBehaviour
{
    public bool PresentationOnly;
    public System.Action<BearTrap> NetworkRelease;
    public void PresentRemote(bool caught,float progress,bool leftFoot=false) { if(PresentationOnly)CaughtLeftFoot=leftFoot;visual?.SetCaught(caught);visual?.SetEscapeProgress(progress); }
    [SerializeField] private Transform leftJaw,rightJaw;
    [SerializeField] private Vector3 pressureCenter=new(.20125f,.04025f,-.0023f);
    [SerializeField] private Vector2 pressureHalfSize=new(.207f,.2645f);
    [SerializeField] private float pressureCorner=.1265f,soleRadius=.045f,footHeight=.08f;
    private readonly Dictionary<GameObject,TrapFootContact.Feet> previousFeet=new();
    private TrapVisualAnimator visual;
    public bool Active {get;private set;}=true;
    public bool HasCaptive=>captive!=null;
    public bool CaughtLeftFoot {get;private set;}
    public Vector3 PressurePosition=>transform.TransformPoint(pressureCenter);
    public Vector2 PressureHalfSize=>pressureHalfSize;
    private SurvivorRestraint captive;
    private void Awake()
    {
        var library=Resources.Load<CombatEquipmentLibrary>("CombatEquipment");
        if(library==null || library.trap==null)return;
        foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
        visual=Instantiate(library.trap,transform,false).GetComponent<TrapVisualAnimator>();
    }
    public bool TryCatch(GameObject target)
    {
        if(PresentationOnly || !Active || captive!=null || target==null || target.GetComponent<LocalPlayerMovement>()==null || target.GetComponent<CapsuleCollider>()==null)return false;
        var feet=TrapFootContact.Read(target);var before=previousFeet.TryGetValue(target,out var cached)?cached:feet;previousFeet[target]=feet;
        bool Touch(Vector3 a,Vector3 b)=>TrapFootContact.Touches(transform.InverseTransformPoint(a),transform.InverseTransformPoint(b),pressureCenter,pressureHalfSize,pressureCorner,soleRadius,footHeight);
        bool left=Touch(before.left,feet.left),right=Touch(before.right,feet.right);
        // Running clips can straddle the mechanism or lift both rendered feet while physics is grounded.
        // Use only the centre of the grounded capsule's base, never its wide body radius.
        bool support=feet.grounded&&Touch(before.grounded?before.ground:feet.ground,feet.ground);
        if(!left&&!right&&!support)return false;
        var restraint=target.GetComponent<SurvivorRestraint>()??target.AddComponent<SurvivorRestraint>();
        if(!restraint.TryCapture(this))return false;
        GameAudio.Play(GameSound.TrapCatch,PressurePosition);
        CaughtLeftFoot=left;captive=restraint;visual?.SetCaught(true);
        CombatBloodEffect.Spawn(target,PressurePosition+Vector3.up*.04f,Vector3.up,CombatBloodEffect.Kind.Trap);
        if(leftJaw!=null)leftJaw.localRotation=Quaternion.Euler(0,0,-65);
        if(rightJaw!=null)rightJaw.localRotation=Quaternion.Euler(0,0,65);
        return true;
    }
    private void OnTriggerEnter(Collider other)=>Evaluate(other);
    private void OnTriggerStay(Collider other)=>Evaluate(other);
    private void Evaluate(Collider other){if(other.attachedRigidbody!=null)TryCatch(other.attachedRigidbody.gameObject);}
    private void OnTriggerExit(Collider other){Evaluate(other);if(other.attachedRigidbody!=null)previousFeet.Remove(other.attachedRigidbody.gameObject);}
    private void Update(){if(captive!=null)visual?.SetEscapeProgress(captive.Progress/TrapEscapeState.Duration);}
    public void Deactivate()
    {
        if(!Active)return;
        Active=false;var previous=captive;captive=null;previousFeet.Clear();
        if(previous!=null&&previous.IsTrapped)previous.Release();
        var trigger=GetComponent<Collider>();if(trigger!=null)trigger.enabled=false;
        if(Application.isPlaying){if(NetworkRelease!=null)NetworkRelease(this);else{gameObject.SetActive(false);Destroy(gameObject);}}
    }
    private void OnDisable(){if(!PresentationOnly)Deactivate();}
    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix=transform.localToWorldMatrix;Gizmos.color=new Color(.9f,.25f,.15f,.8f);
        Gizmos.DrawWireCube(pressureCenter,new Vector3(pressureHalfSize.x*2,.04f,pressureHalfSize.y*2));
    }
}
