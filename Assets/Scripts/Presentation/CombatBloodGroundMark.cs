using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Cosmetic floor stain. Supported patch checks, shared resources, bounded lifetime.</summary>
public sealed class CombatBloodGroundMark : MonoBehaviour
{
    public const int Limit=24;
    public const float Duration=7,FadeStart=4;
    private static readonly List<CombatBloodGroundMark> live=new();
    private static readonly int ColorId=Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock properties;
    private MeshRenderer visual;private double started;
    public float Opacity {get;private set;}=.82f;
    public static int SpawnedCount {get;private set;}
    public static int ActiveCount {get{live.RemoveAll(x=>x==null);return live.Count;}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){live.Clear();SpawnedCount=0;}
    private void Awake()=>properties=new MaterialPropertyBlock();

    public static bool TrySpawn(GameObject victim,Vector3 hint,float size)
    {
        if(victim==null||!victim.activeInHierarchy)return false;
        var capsule=victim.GetComponent<CapsuleCollider>();var body=victim.GetComponent<Rigidbody>();
        if(capsule==null)return false;
        float footY=victim.transform.TransformPoint(capsule.center-Vector3.up*capsule.height*.5f).y+(body!=null?body.position.y-victim.transform.position.y:0);
        bool Floor(Vector3 at,out RaycastHit floor)
        {
            floor=default;bool found=false;
            foreach(var hit in Physics.RaycastAll(new Vector3(at.x,footY+.4f,at.z),Vector3.down,.95f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(victim.transform)&&hit.rigidbody==null&&hit.normal.y>.8f&&(!found||hit.distance<floor.distance)){floor=hit;found=true;}
            return found;
        }
        if(!Floor(hint,out var centre))return false;
        var rotation=Quaternion.FromToRotation(Vector3.up,centre.normal)*Quaternion.Euler(0,(SpawnedCount*137.5f)%360,0);
        // All edges must have support on the same plane, including seams between floor colliders.
        foreach(var offset in new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),Vector3.left*.5f,Vector3.right*.5f,Vector3.forward*.5f,Vector3.back*.5f})
            if(!Floor(centre.point+rotation*(offset*size),out var edge)||Vector3.Dot(edge.normal,centre.normal)<.98f||Mathf.Abs(Vector3.Dot(edge.point-centre.point,centre.normal))>.025f)return false;
        foreach(var obstacle in Physics.OverlapBox(centre.point+centre.normal*.035f,new Vector3(size*.5f,.015f,size*.5f),rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!obstacle.transform.IsChildOf(victim.transform)&&obstacle.attachedRigidbody==null)return false;
        return Create(victim,centre.point,centre.normal,rotation,size);
    }
    public static bool TryWall(GameObject victim,Vector3 impact,Vector3 direction,float size)
    {
        RaycastHit? nearest=null;
        foreach(var hit in Physics.RaycastAll(impact,direction.normalized,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(victim.transform)&&hit.rigidbody==null&&Mathf.Abs(hit.normal.y)<.4f&&(!nearest.HasValue||hit.distance<nearest.Value.distance))nearest=hit;
        if(!nearest.HasValue)return false;
        var centre=nearest.Value;var rotation=Quaternion.FromToRotation(Vector3.up,centre.normal)*Quaternion.Euler(0,(SpawnedCount*137.5f)%360,0);
        // All corners must hit the same receiving plane: never bridge a doorway or wrap over an edge.
        foreach(var offset in new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f)})
        {
            Vector3 point=centre.point+rotation*(offset*size);
            if(!Physics.Raycast(point+centre.normal*.08f,-centre.normal,out var edge,.14f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||edge.rigidbody!=null||Vector3.Dot(edge.normal,centre.normal)<.99f||Mathf.Abs(Vector3.Dot(edge.point-centre.point,centre.normal))>.02f)return false;
        }
        return Create(victim,centre.point,centre.normal,rotation,size);
    }
    private static bool Create(GameObject victim,Vector3 point,Vector3 normal,Quaternion rotation,float size)
    {
        var materials=Resources.LoadAll<Material>("VFX/BloodSurfaces");
        var material=materials.Length>0?materials[SpawnedCount%materials.Length]:Resources.Load<Material>("VFX/BloodGroundURP");
        var mesh=Resources.Load<Mesh>("VFX/BloodGroundQuad");if(material==null||mesh==null)return false;
        while(ActiveCount>=Limit){var old=live[0];live.RemoveAt(0);old.gameObject.SetActive(false);Destroy(old.gameObject);}
        var go=new GameObject("Temporary blood stain",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(victim.transform.parent,false);go.transform.SetPositionAndRotation(point+normal*.008f,rotation);go.transform.localScale=Vector3.one*size;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var mark=go.AddComponent<CombatBloodGroundMark>();mark.visual=go.GetComponent<MeshRenderer>();mark.visual.sharedMaterial=material;mark.visual.shadowCastingMode=ShadowCastingMode.Off;mark.visual.receiveShadows=false;mark.visual.lightProbeUsage=LightProbeUsage.Off;mark.visual.reflectionProbeUsage=ReflectionProbeUsage.Off;
        mark.started=Time.unscaledTimeAsDouble;live.Add(mark);SpawnedCount++;mark.Apply();return true;
    }
    private void Apply(){properties.SetColor(ColorId,new Color(.7f,.58f,.6f,Opacity));visual.SetPropertyBlock(properties);}
    private void Update(){float age=(float)(Time.unscaledTimeAsDouble-started);if(age>=Duration){Destroy(gameObject);return;}Opacity=.82f*(1-Mathf.InverseLerp(FadeStart,Duration,age));Apply();}
    private void OnDestroy()=>live.Remove(this);
}
