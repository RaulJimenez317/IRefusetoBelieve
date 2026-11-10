using System.Collections.Generic;
using UnityEngine;

/// <summary>Short cosmetic drip trail after a confirmed hit. Reads movement; never controls it.</summary>
public sealed class CombatBloodTrail : MonoBehaviour
{
    public const int Limit=8,MaxMarks=6;
    public const float Duration=2.5f,TrapDuration=8;
    private static readonly List<CombatBloodTrail> live=new();
    private GameObject victim;private Rigidbody body;private Vector3 lastMark,lastSample,initial;
    private double end,next;private int marks;private CombatBloodEffect.Kind source;
    public static int ActiveCount {get{live.RemoveAll(x=>x==null);return live.Count;}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetStatics()=>live.Clear();
    public static void Begin(GameObject victim,Vector3 impact,CombatBloodEffect.Kind source)
    {
        // Renew the same victim's short visual trail instead of stacking emitters on repeated wounds.
        foreach(var trace in live.ToArray())if(trace!=null&&trace.victim==victim){live.Remove(trace);trace.gameObject.SetActive(false);Destroy(trace.gameObject);}
        while(ActiveCount>=Limit){var old=live[0];live.RemoveAt(0);old.gameObject.SetActive(false);Destroy(old.gameObject);}
        var go=new GameObject("Temporary blood drips");go.transform.SetParent(victim.transform.parent,false);var trail=go.AddComponent<CombatBloodTrail>();
        trail.victim=victim;trail.body=victim.GetComponent<Rigidbody>();trail.source=source;trail.initial=impact;trail.lastSample=trail.body!=null?trail.body.position:victim.transform.position;trail.lastMark=trail.lastSample;trail.end=Time.unscaledTimeAsDouble+(source==CombatBloodEffect.Kind.Trap?TrapDuration:Duration);trail.next=Time.unscaledTimeAsDouble+.18;live.Add(trail);
    }
    private void Update()
    {
        if(victim==null||!victim.activeInHierarchy||Time.unscaledTimeAsDouble>=end||marks>=MaxMarks){Destroy(gameObject);return;}
        Vector3 position=body!=null?body.position:victim.transform.position;
        if(Vector3.Distance(position,lastSample)>1.8f||Mathf.Abs(position.y-lastSample.y)>.65f){Destroy(gameObject);return;}lastSample=position;
        if(Time.unscaledTimeAsDouble<next)return;
        if(marks==0)
        {
            if(!CombatBloodGroundMark.TrySpawn(victim,initial,source==CombatBloodEffect.Kind.Trap?.65f:1.1f))CombatBloodGroundMark.TrySpawn(victim,position,.4f);
            marks++;lastMark=position;next=Time.unscaledTimeAsDouble+.22;return;
        }
        if(Vector3.ProjectOnPlane(position-lastMark,Vector3.up).sqrMagnitude<.45f*.45f)return;
        CombatBloodGroundMark.TrySpawn(victim,position,marks%2==0?.24f:.18f);marks++;lastMark=position;next=Time.unscaledTimeAsDouble+.22;
    }
    private void OnDestroy()=>live.Remove(this);
}
