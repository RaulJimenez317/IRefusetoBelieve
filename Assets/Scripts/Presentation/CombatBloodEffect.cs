using System.Collections.Generic;
using UnityEngine;

/// <summary>Bounded cosmetic bursts. Only confirmed gameplay branches call Spawn.</summary>
[RequireComponent(typeof(ParticleSystem))]
public sealed class CombatBloodEffect : MonoBehaviour
{
    public enum Kind { SurvivorHit, Trap, MonsterShot }
    public const int Limit=8;
    public const float Duration=1.6f;
    private static readonly List<CombatBloodEffect> live=new();
    private static readonly System.Random random=new(); // Never consume gameplay's UnityEngine.Random stream.
    private double expires;
    [SerializeField] private Material splashMaterial;
    public int EmittedDrops {get;private set;}
    public int EmittedSplashes {get;private set;}
    public Kind Source {get;private set;}
    public static int SpawnedCount {get;private set;}
    // Optional presentation-only preview. A scoped demo can consume an already-confirmed impact.
    public static System.Func<GameObject,Vector3,Vector3,Kind,bool> PresentationOverride {get;set;}
    public static int ActiveCount {get{live.RemoveAll(x=>x==null);return live.Count;}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){live.Clear();SpawnedCount=0;PresentationOverride=null;}

    public static void Spawn(GameObject victim,Vector3 position,Vector3 outward,Kind kind)
    {
        if(victim!=null&&PresentationOverride?.Invoke(victim,position,outward,kind)==true)return;
        var prefab=Resources.Load<CombatBloodEffect>("VFX/CombatBlood");
        if(prefab==null||victim==null)return;
        while(ActiveCount>=Limit){var oldest=live[0];live.RemoveAt(0);oldest.gameObject.SetActive(false);Destroy(oldest.gameObject);}
        var effect=Instantiate(prefab,position,Quaternion.identity,victim.transform.parent);
        effect.Source=kind;effect.expires=Time.unscaledTimeAsDouble+Duration;live.Add(effect);SpawnedCount++;
        var particles=effect.GetComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);particles.Play();
        // LocalCombat passes the surface direction toward the attacker. Spray continues away from the blade.
        Vector3 direction=outward.sqrMagnitude>.001f?outward.normalized:Vector3.forward;
        if(kind==Kind.SurvivorHit)direction=-direction;
        var main=particles.main;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        effect.EmittedDrops=kind==Kind.MonsterShot?5:kind==Kind.Trap?32:48;
        int count=effect.EmittedDrops;
        for(int i=0;i<count;i++)
        {
            float Sample(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            var emit=new ParticleSystem.EmitParams
            {
                position=position+new Vector3(Sample(-.035f,.035f),Sample(-.02f,.02f),Sample(-.035f,.035f)),
                velocity=direction*Sample(kind==Kind.MonsterShot?.35f:.65f,kind==Kind.MonsterShot?.9f:2.2f)+new Vector3(Sample(kind==Kind.MonsterShot?-.55f:-.75f,kind==Kind.MonsterShot?.55f:.75f),Sample(.25f,kind==Kind.MonsterShot?1.05f:1.3f),Sample(kind==Kind.MonsterShot?-.55f:-.75f,kind==Kind.MonsterShot?.55f:.75f)),
                startSize=Sample(kind==Kind.MonsterShot?.018f:.025f,kind==Kind.MonsterShot?.035f:kind==Kind.Trap?.065f:.075f),
                startLifetime=Sample(kind==Kind.MonsterShot?.45f:.55f,kind==Kind.MonsterShot?1.15f:1.35f),
                startColor=new Color(.85f,.75f,.78f,Sample(.75f,.95f)),
                rotation=Sample(0,360)
            };
            particles.Emit(emit,1);
        }
        // One cosmetic collision plane at the real floor. No colliders or rigidbodies are created.
        RaycastHit? floor=null;
        foreach(var hit in Physics.RaycastAll(position+Vector3.up*.05f,Vector3.down,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(victim.transform)&&hit.normal.y>.7f&&hit.rigidbody==null&&(!floor.HasValue||hit.distance<floor.Value.distance))floor=hit;
        if(floor.HasValue)
        {
            var plane=new GameObject("Blood floor plane").transform;plane.SetParent(effect.transform,false);
            plane.SetPositionAndRotation(floor.Value.point+floor.Value.normal*.008f,Quaternion.FromToRotation(Vector3.up,floor.Value.normal));
            var collision=particles.collision;collision.enabled=true;collision.type=ParticleSystemCollisionType.Planes;collision.SetPlane(0,plane);collision.dampen=.65f;collision.bounce=.05f;collision.lifetimeLoss=.7f;
        }
        if(kind!=Kind.MonsterShot)
        {
            effect.EmitSplash(position,direction,kind);
            CombatBloodTrail.Begin(victim,position,kind);
            // One nearby receiving surface; the floor is owned by the existing trail, never duplicated here.
            if(kind==Kind.SurvivorHit)CombatBloodGroundMark.TryWall(victim,position,direction,1.2f);
        }
    }
    private void EmitSplash(Vector3 position,Vector3 direction,Kind kind)
    {
        if(splashMaterial==null)return;
        var go=new GameObject("Irregular main blood splash");go.transform.SetParent(transform,false);
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=.1f;main.maxParticles=3;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.45f;main.useUnscaledTime=true;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
        var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.95f,0),new GradientAlphaKey(.8f,.4f),new GradientAlphaKey(0,1)});color.color=gradient;
        var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=splashMaterial;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        ps.Play();EmittedSplashes=kind==Kind.Trap?2:3;
        Vector3 side=Vector3.Cross(Vector3.up,direction).normalized;if(side.sqrMagnitude<.1f)side=Vector3.right;
        for(int i=0;i<EmittedSplashes;i++)ps.Emit(new ParticleSystem.EmitParams{position=position+side*(i-1)*.045f,velocity=direction*(.85f+i*.45f)+side*(i-1)*.4f+Vector3.up*.35f,startSize=(kind==Kind.Trap?.45f:.85f)+i*.14f,startLifetime=.35f+i*.075f,startColor=new Color(.85f,.7f,.75f,.9f),rotation=i*53+SpawnedCount*19},1);
    }
    private void Update(){if(Time.unscaledTimeAsDouble>=expires)Destroy(gameObject);}
    private void OnDestroy()=>live.Remove(this);
}
